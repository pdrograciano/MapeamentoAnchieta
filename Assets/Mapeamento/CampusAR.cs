using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public sealed class CampusAR : MonoBehaviour
{
    public Camera vista;
    public GameObject pin;
    public TextAsset catalogo;
    public Material fundo;

    GeoPoint[] pontos;
    Transform[] marcadores;
    float[] distancias, rumos;
    WebCamTexture video;
    Transform tela;
    Material material;
    Font fonte;
    GUIStyle titulo, texto, etiqueta, botao;
    bool demo, posePronta, iniciando, permissaoAusente;
    bool cameraAutorizada, orientacaoDisponivel;
    float rumo, inclinacao, declinacao;
    double ultimaLeitura = -1;
    int selecionado;
    const double LatDemo = -23.21582, LonDemo = -46.89167;
    static readonly Color Marinho = new(.035f, .075f, .13f, .94f);
    static readonly Color Azul = new(.10f, .31f, .51f, .98f);
    static readonly Color Claro = new(.73f, .82f, .89f);

#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject sensor;
#endif
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int CampusMotionStart();
    [DllImport("__Internal")] static extern int CampusMotionView([Out] float[] values);
    [DllImport("__Internal")] static extern void CampusMotionStop();
    readonly float[] iosView = new float[6];
#endif

    void Awake()
    {
        Application.targetFrameRate = 60;
        pontos = JsonUtility.FromJson<GeoCampus>(catalogo.text).points;
        marcadores = new Transform[pontos.Length];
        distancias = new float[pontos.Length];
        rumos = new float[pontos.Length];
        for (int i = 0; i < pontos.Length; i++)
        {
            marcadores[i] = Instantiate(pin).transform;
            marcadores[i].name = pontos[i].name;
            marcadores[i].gameObject.SetActive(false);
        }
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        tela = quad.transform;
        tela.SetParent(vista.transform, false);
        tela.localPosition = new Vector3(0, 0, 480);
        material = new Material(fundo);
        quad.GetComponent<Renderer>().sharedMaterial = material;
        quad.SetActive(false);
        fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    IEnumerator Start()
    {
        if (Application.isEditor || !Application.isMobilePlatform)
        {
            EntrarDemo();
            yield break;
        }
        yield return IniciarCampo();
    }

    IEnumerator IniciarCampo()
    {
        if (iniciando) yield break;
        iniciando = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            bool respondeu = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => respondeu = true;
            callbacks.PermissionDenied += _ => respondeu = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            yield return new WaitUntil(() => respondeu);
        }
        cameraAutorizada = Permission.HasUserAuthorizedPermission(Permission.Camera);
        if (cameraAutorizada && !Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            bool respondeu = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => respondeu = true;
            callbacks.PermissionDenied += _ => respondeu = true;
            Permission.RequestUserPermissions(new[] { Permission.FineLocation, Permission.CoarseLocation }, callbacks);
            yield return new WaitUntil(() => respondeu);
        }
        permissaoAusente = !cameraAutorizada || !Permission.HasUserAuthorizedPermission(Permission.FineLocation);
#else
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        cameraAutorizada = Application.HasUserAuthorization(UserAuthorization.WebCam);
        permissaoAusente = !cameraAutorizada;
#endif
        if (cameraAutorizada && video == null)
        {
            var traseira = WebCamTexture.devices.FirstOrDefault(d => !d.isFrontFacing);
            if (!string.IsNullOrEmpty(traseira.name))
                video = new WebCamTexture(traseira.name, 1280, 720, 30);
        }
        if (video != null && !video.isPlaying) video.Play();
        if (!permissaoAusente && Input.location.status != LocationServiceStatus.Running)
            Input.location.Start(5, 1);
        IniciarOrientacao();
        iniciando = false;
    }

    void IniciarOrientacao()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (sensor == null)
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            sensor = new AndroidJavaObject("br.edu.mapeamento.AnchietaSensors", activity);
        }
        orientacaoDisponivel = sensor.Call<bool>("start");
#elif UNITY_IOS && !UNITY_EDITOR
        orientacaoDisponivel = CampusMotionStart() == 1;
#endif
    }

    void PararCampo()
    {
        if (video != null && video.isPlaying) video.Stop();
        Input.location.Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
        sensor?.Call("stop");
#elif UNITY_IOS && !UNITY_EDITOR
        CampusMotionStop();
#endif
        ultimaLeitura = -1;
        posePronta = false;
    }

    void OnApplicationPause(bool pause)
    {
        if (demo || iniciando || !Application.isMobilePlatform) return;
        if (pause) PararCampo();
        else StartCoroutine(IniciarCampo());
    }

    void OnDestroy()
    {
        PararCampo();
        if (video != null) Destroy(video);
#if UNITY_ANDROID && !UNITY_EDITOR
        sensor?.Dispose();
#endif
    }

    void EntrarDemo()
    {
        PararCampo();
        demo = true;
        AtualizarPontos(LatDemo, LonDemo);
        rumo = rumos[selecionado];
        inclinacao = 0;
        posePronta = true;
    }

    void AtualizarPontos(double latitude, double longitude)
    {
        for (int i = 0; i < pontos.Length; i++)
            GeoCampus.Direction(latitude, longitude, pontos[i], out distancias[i], out rumos[i]);
    }

    bool Orientacao(out Quaternion pose)
    {
        pose = Quaternion.identity;
        float[] view = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (orientacaoDisponivel) view = sensor.Call<float[]>("view");
#elif UNITY_IOS && !UNITY_EDITOR
        if (orientacaoDisponivel && CampusMotionView(iosView) == 1) view = iosView;
#endif
        if (view == null || view.Length != 6) return false;
        var frente = new Vector3(view[0], view[1], view[2]);
        var cima = new Vector3(view[3], view[4], view[5]);
        pose = Quaternion.Euler(0, declinacao, 0) * Quaternion.LookRotation(frente, cima);
        return true;
    }

    void Update()
    {
        bool videoPronto = !demo && video != null && video.isPlaying && video.width > 16;
        tela.gameObject.SetActive(videoPronto);
        if (videoPronto) AtualizarFundo();
        Quaternion pose = vista.transform.rotation;
        bool atualizarPose = false;
        if (demo)
        {
            rumo += (Input.GetKey(KeyCode.RightArrow) ? 1 : Input.GetKey(KeyCode.LeftArrow) ? -1 : 0) * 50 * Time.deltaTime;
            inclinacao = Mathf.Clamp(inclinacao + (Input.GetKey(KeyCode.DownArrow) ? 1 : Input.GetKey(KeyCode.UpArrow) ? -1 : 0) * 45 * Time.deltaTime, -45, 45);
            for (int i = 0; i < pontos.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Selecionar(i);
            pose = Quaternion.Euler(inclinacao, rumo, 0);
            atualizarPose = true;
            posePronta = true;
        }
        else
        {
            bool recebendoGPS = Input.location.status == LocationServiceStatus.Running;
            var fix = recebendoGPS ? Input.location.lastData : default;
            var idade = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - fix.timestamp;
            bool gps = !permissaoAusente && recebendoGPS &&
                fix.horizontalAccuracy > 0 && fix.horizontalAccuracy <= 40 && idade <= 25 && idade >= -5;
            if (gps && fix.timestamp != ultimaLeitura)
            {
                AtualizarPontos(fix.latitude, fix.longitude);
#if UNITY_ANDROID && !UNITY_EDITOR
                using var tipo = new AndroidJavaClass("br.edu.mapeamento.AnchietaSensors");
                declinacao = tipo.CallStatic<float>("declination", fix.latitude, fix.longitude, fix.altitude);
#endif
                ultimaLeitura = fix.timestamp;
            }
            atualizarPose = videoPronto && gps && Orientacao(out pose);
        }
        if (atualizarPose)
        {
            vista.transform.rotation = posePronta && !demo ? Quaternion.Slerp(vista.transform.rotation, pose,
                1 - Mathf.Exp(-10 * Time.deltaTime)) : pose;
            posePronta = true;
        }
        else posePronta = false;
        for (int i = 0; i < pontos.Length; i++)
        {
            var alvo = marcadores[i];
            bool ativo = posePronta && distancias[i] <= 850 && distancias[i] >= 3 &&
                (i == selecionado);
            alvo.gameObject.SetActive(ativo);
            if (!ativo) continue;
            float profundidade = Mathf.Clamp(distancias[i], 12, 350);
            alvo.position = Quaternion.Euler(0, rumos[i], 0) * new Vector3(0, 0, profundidade);
            alvo.rotation = Quaternion.Euler(0, rumos[i], 0);
            alvo.localScale = Vector3.one * (profundidade * .089f);
        }
    }

    void AtualizarFundo()
    {
        int angle = video.videoRotationAngle;
        float radians = angle * Mathf.Deg2Rad;
        float videoAspect = angle % 180 == 90 ? (float)video.height / video.width : (float)video.width / video.height;
        float aspect = vista.aspect;
        // Crop to cover the viewport without changing proportions.
        float cropX = Mathf.Min(1, aspect / videoAspect);
        float cropY = Mathf.Min(1, videoAspect / aspect);
        material.mainTexture = video;
        material.SetVector("_VideoTransform", new Vector4(cropX, cropY, Mathf.Cos(radians), Mathf.Sin(radians)));
        material.SetFloat("_Mirror", video.videoVerticallyMirrored ? 1 : 0);
        float h = 960 * Mathf.Tan(vista.fieldOfView * .5f * Mathf.Deg2Rad);
        tela.localScale = new Vector3(h * aspect * 1.003f, h * 1.003f, 1);
    }

    void Selecionar(int index)
    {
        selecionado = index;
        if (demo) rumo = rumos[index];
    }

    GUIStyle Estilo(int tamanho, Color cor, bool bold = false)
    {
        var estilo = new GUIStyle(GUI.skin.label)
        {
            font = fonte, fontSize = tamanho, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft, wordWrap = false
        };
        estilo.normal.textColor = cor;
        return estilo;
    }

    void Bloco(Rect rect, Color cor)
    {
        GUI.color = cor;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (pontos == null) return;
        Rect area = Screen.safeArea;
        float escala = Mathf.Clamp(area.width / 440f, .85f, 2.5f);
        float x = area.x / escala, y = (Screen.height - area.yMax) / escala;
        float w = area.width / escala, h = area.height / escala;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1));
        titulo ??= Estilo(24, Color.white, true);
        texto ??= Estilo(15, Claro);
        etiqueta ??= Estilo(18, Color.white, true);
        botao ??= Estilo(16, Color.white, true);
        botao.alignment = TextAnchor.MiddleCenter;
        var ponto = pontos[selecionado];

        if (marcadores[selecionado].gameObject.activeSelf)
        {
            var alvo = marcadores[selecionado];
            var uv = vista.WorldToViewportPoint(alvo.position + Vector3.up * alvo.localScale.y * 1.12f);
            float px = uv.x * Screen.width / escala, py = (1 - uv.y) * Screen.height / escala;
            if (uv.z > 0 && px > x + 20 && px < x + w - 20 && py > y + 110 && py < y + h - 151)
            {
                string label = ponto.name;
                float largura = etiqueta.CalcSize(new GUIContent(label)).x + 28;
                var box = new Rect(Mathf.Clamp(px - largura / 2, x + 8, x + w - largura - 8), py - 31, largura, 31);
                Bloco(box, Marinho);
                GUI.Label(new Rect(box.x + 14, box.y, largura - 18, 31), label, etiqueta);
            }
        }

        Bloco(new Rect(x, y, w, 85), Marinho);
        GUI.Label(new Rect(x + 17, y + 6, w - 34, 35), "Mapeamento Anchieta", titulo);
        GUI.Label(new Rect(x + 17, y + 41, w - 34, 31), demo ? "DEMONSTRAÇÃO • GPS SIMULADO" : "Campus Prof. Pedro C. Fornari", texto);
        float baseY = y + h - 135;
        Bloco(new Rect(x, baseY, w, 135), Marinho);
        string status = demo ? $"Distância simulada · {distancias[selecionado]:0} m" : StatusCampo();
        GUI.Label(new Rect(x + 16, baseY + 4, w - 32, 22), status, texto);
        GUI.Label(new Rect(x + 61, baseY + 33, w - 122, 41), ponto.name, botao);
        Botao(new Rect(x + 12, baseY + 32, 44, 44), "‹", () => Selecionar((selecionado + pontos.Length - 1) % pontos.Length));
        Botao(new Rect(x + w - 56, baseY + 32, 44, 44), "›", () => Selecionar((selecionado + 1) % pontos.Length));
        if (Application.isMobilePlatform)
        {
            Botao(new Rect(x + 12, baseY + 84, w - 24, 39), demo ? "Voltar à câmera" : permissaoAusente ? "Autorizar câmera e localização" : "Modo demonstração", () =>
            {
                if (demo || permissaoAusente) { demo = false; StartCoroutine(IniciarCampo()); }
                else EntrarDemo();
            });
        }
        else GUI.Label(new Rect(x + 17, baseY + 88, w - 34, 33), "1–6 seleciona   •   Setas mudam a direção", texto);
    }

    void Botao(Rect area, string label, System.Action acao)
    {
        Bloco(area, Azul);
        if (GUI.Button(area, label, botao)) acao();
    }

    string StatusCampo()
    {
        if (iniciando) return "Inicializando câmera e localização…";
        if (permissaoAusente) return "Permita câmera e localização exata.";
        if (video == null) return "Câmera traseira indisponível.";
        if (!Input.location.isEnabledByUser) return "Ative a localização no aparelho.";
        if (!orientacaoDisponivel) return "Sensor de orientação indisponível.";
        if (!posePronta) return "Aguardando câmera, GPS e bússola…";
        float d = distancias[selecionado];
        if (d > 850) return "Distante do campus · " + (d / 1000).ToString("0.0") + " km";
        if (d < 3) return "Você chegou ao ponto.";
        var frente = vista.transform.forward;
        float atual = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
        float delta = Mathf.DeltaAngle(atual, rumos[selecionado]);
        string instrucao = Mathf.Abs(delta) < 13 ? "Aponte para o prédio" : delta < 0 ? "Vire à esquerda" : "Vire à direita";
        return $"{d:0} m · {instrucao}";
    }
}
