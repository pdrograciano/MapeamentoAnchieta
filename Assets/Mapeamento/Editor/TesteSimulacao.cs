using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TesteSimulacao
{
    const string Flag = "Mapeamento.ExecutandoSimulacao";
    const string Scene = "Assets/Mapeamento/MapeamentoAnchieta.unity";
    static int index;
    static double aguardar;

    static TesteSimulacao()
    {
        EditorApplication.playModeStateChanged += Estado;
    }

    public static void Executar()
    {
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }

    static void Estado(PlayModeStateChange estado)
    {
        if (estado != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
        SessionState.EraseBool(Flag);
        index = 0;
        aguardar = EditorApplication.timeSinceStartup + 1;
        EditorApplication.update += Conferir;
    }

    static void Conferir()
    {
        if (EditorApplication.timeSinceStartup < aguardar)
        {
            EditorApplication.QueuePlayerLoopUpdate();
            return;
        }
        try
        {
            var app = UnityEngine.Object.FindFirstObjectByType<CampusAR>();
            var pontos = JsonUtility.FromJson<GeoCampus>(app.catalogo.text).points;
            if (index < pontos.Length)
            {
                app.SendMessage("Selecionar", index);
                index += pontos.Length;
                aguardar = EditorApplication.timeSinceStartup + .4;
                return;
            }

            int atual = index - pontos.Length;
            var ponto = pontos[atual];
            var pino = GameObject.Find(ponto.name);
            if (!pino) throw new Exception("Pino inativo: " + ponto.name);
            if (pontos.Count(p => GameObject.Find(p.name)) != 1)
                throw new Exception("A seleção mostrou outro destino.");
            var uv = app.vista.WorldToViewportPoint(pino.transform.position);
            if (uv.z <= 0 || Mathf.Abs(uv.x - .5f) > .01f)
                throw new Exception("Pino fora do centro: " + ponto.name);
            GeoCampus.Direction(-23.21582, -46.89167, ponto, out float metros, out float rumo);
            var dir = Quaternion.Euler(0, rumo, 0) * Vector3.forward;
            if (Vector3.Angle(dir, pino.transform.position) > .2f)
                throw new Exception("Pino com azimute incorreto: " + ponto.name);
            if (atual == 0) VerificarRender(app.vista);
            Debug.Log($"SIMULACAO_OK: {ponto.name}, {metros:0} m, azimute {rumo:0.0}°");
            if (atual + 1 == pontos.Length)
            {
                EditorApplication.update -= Conferir;
                Debug.Log("SIMULACAO_COMPLETA: seis pinos e renderização do FBX.");
                EditorApplication.Exit(0);
            }
            else
            {
                index = atual + 1;
                aguardar = EditorApplication.timeSinceStartup;
            }
        }
        catch (Exception exception)
        {
            EditorApplication.update -= Conferir;
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    static void VerificarRender(Camera camera)
    {
        var rt = new RenderTexture(440, 720, 24);
        var originalTarget = camera.targetTexture;
        var originalActive = RenderTexture.active;
        var image = new Texture2D(440, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 440, 720), 0, 0);
            image.Apply();
            if (image.GetPixels32().Count(c => c.r > c.g * 2 && c.r > c.b * 1.5 && c.r > 100) < 100)
                throw new Exception("O FBX vermelho não foi renderizado.");
            string dir = Environment.GetEnvironmentVariable("MAPEAMENTO_TESTE_DIR");
            if (Directory.Exists(dir)) File.WriteAllBytes(Path.Combine(dir, "pino-unity.png"), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = originalActive;
            camera.targetTexture = originalTarget;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
