using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MontarCampus
{
    const string Dir = "Assets/Mapeamento/";
    const string Scene = Dir + "MapeamentoAnchieta.unity";

    [MenuItem("Mapeamento/Preparar cena")]
    public static void Criar()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Câmera AR").AddComponent<Camera>();
        camera.gameObject.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.08f, .15f, .22f);
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 550f;
        camera.fieldOfView = 64;

        var projeto = new GameObject("Mapeamento Anchieta").AddComponent<CampusAR>();
        projeto.vista = camera;
        projeto.catalogo = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "PontosCampus.json");
        projeto.fundo = Material("Fundo", "Mapeamento/CameraFundo", Color.white);
        projeto.pin = Modelo();
        var luz = new GameObject("Luz dos pinos").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1;
        luz.transform.rotation = Quaternion.Euler(30, -35, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.7f, .7f, .7f);

        PlayerSettings.productName = "MapeamentoAnchieta";
        PlayerSettings.companyName = "MVRA";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "br.edu.mapeamentoanchieta");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "br.edu.mapeamentoanchieta");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.iOS.cameraUsageDescription = "Mostra a câmera para exibir os prédios do campus em realidade aumentada.";
        PlayerSettings.iOS.locationUsageDescription = "Calcula a direção e a distância até os prédios do campus.";
        EditorSettings.enterPlayModeOptionsEnabled = false;
        EditorSceneManager.SaveScene(scene, Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
        Validar();
    }

    static Material Material(string name, string shader, Color color)
    {
        string path = Dir + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find(shader));
        if (material.HasProperty("_Color")) material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Modelo()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "map_pin.fbx");
        if (!asset) throw new Exception("Modelo FBX não importado.");
        var root = new GameObject("Pino");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) throw new Exception("FBX sem malha.");
        var bounds = renderers[0].bounds;
        var material = Material("Vermelho", "Standard", new Color(.91f, .12f, .17f));
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            var slots = renderer.sharedMaterials;
            Array.Fill(slots, material);
            renderer.sharedMaterials = slots;
        }
        Debug.Log("PIN_BOUNDS: " + bounds);
        float factor = 1 / bounds.size.y;
        model.transform.localScale *= factor;
        model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * factor;
        var result = PrefabUtility.SaveAsPrefabAsset(root, Dir + "Pino.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return result;
    }

    [MenuItem("Mapeamento/Validar pontos")]
    public static void Validar()
    {
        var campus = UnityEngine.Object.FindFirstObjectByType<CampusAR>();
        if (campus == null)
        {
            EditorSceneManager.OpenScene(Scene);
            campus = UnityEngine.Object.FindFirstObjectByType<CampusAR>();
        }
        if (!campus || !campus.vista || !campus.pin || !campus.catalogo || !campus.fundo)
            throw new Exception("Cena incompleta.");
        var points = JsonUtility.FromJson<GeoCampus>(campus.catalogo.text).points;
        if (points.Length != 6) throw new Exception("Catálogo incompleto.");
        float min = float.PositiveInfinity;
        for (int i = 0; i < points.Length; i++)
        for (int j = i + 1; j < points.Length; j++)
        {
            GeoCampus.Direction(points[i].latitude, points[i].longitude, points[j], out float dist, out float bearing);
            if (!float.IsFinite(dist) || dist < 50 || !float.IsFinite(bearing))
                throw new Exception("Pontos inválidos ou próximos demais.");
            min = Mathf.Min(min, dist);
        }
        Debug.Log($"MAPEAMENTO_VALIDADO: {points.Length} pontos, menor distância {min:0.00} m.");
    }

    [MenuItem("Mapeamento/Gerar APK Android")]
    public static void BuildAndroid()
    {
        Validar();
#if UNITY_ANDROID
        string localSdk = Environment.GetEnvironmentVariable("MAPEAMENTO_ANDROID_SDK");
        if (Directory.Exists(localSdk)) UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = localSdk;
#endif
        EditorUserBuildSettings.buildAppBundle = false;
        string apk = Path.GetFullPath("../MapeamentoAnchieta.apk");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = apk,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("APK: " + report.summary.result);
        Debug.Log("MAPEAMENTO_APK_PRONTO: " + apk);
    }

    public static void CriarECompilar()
    {
        Criar();
        BuildAndroid();
    }
}
