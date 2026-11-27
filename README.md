# MapeamentoAnchieta

Aplicativo de realidade aumentada por localização para o Campus Prof. Pedro C. Fornari, em Jundiaí. Atividade 03 de MVRA.

[Baixar o APK Android na página de versões](https://github.com/pdrograciano/MapeamentoAnchieta/releases).

## Testar no campus

1. Instale o APK em um Android 10 ou superior com câmera, GPS e sensor de orientação. Abra **MapeamentoAnchieta** e permita a câmera e a localização exata durante o uso.
2. Vá a um ponto ao ar livre no campus. Mantenha o celular na vertical e aguarde o GPS. Se a direção estiver instável, afaste-se de metal e gire o celular em forma de oito para calibrar a bússola.
3. Escolha um destino com **‹** e **›**. Siga a indicação na parte inferior e aponte para o edifício. O pino vermelho aparece na direção do destino com o nome acima. A distância exibida é em linha reta.
4. Para o vídeo da atividade, apresente a ideia do aplicativo, mostre o prédio real e aponte o celular para enquadrar seu pino. Repita para os quatro prédios numerados, o Prédio Administrativo e o Anfiteatro. Grave em MP4. O modo demonstração é identificado na interface e serve para ensaiar.

## Abrir e editar no Unity

- Editor: Unity 6000.6.0f1. Adicione a pasta do projeto no Unity Hub e abra `Assets/Mapeamento/MapeamentoAnchieta.unity`.
- Pressione Play para a demonstração. Use as teclas 1 a 6 para escolher o destino e as setas para mudar a direção.
- No Inspector, o objeto **Mapeamento Anchieta** reúne a câmera, o prefab do pino, o catálogo e o material de fundo.
- `Assets/Mapeamento/PontosCampus.json` contém latitude e longitude dos centros dos contornos. Os IDs apontam para os objetos correspondentes do [OpenStreetMap](https://www.openstreetmap.org/way/326572858).
- `GeoCampus.cs` calcula distância e azimute. `CampusAR.cs` combina esses dados com a direção da câmera. `CameraFundo.shader` orienta e dimensiona a imagem ao fundo.
- O código Java do sensor Android está em `CodigoNativo/AnchietaSensors.java`. A biblioteca AAR em `Assets/Plugins/Android` inclui o código compilado e o manifesto de permissões. A integração experimental com Core Motion está em `Assets/Plugins/iOS`.
- Em **File → Build Profiles**, selecione Android. Com Android Build Support, SDK, NDK e OpenJDK instalados, use **Mapeamento → Gerar APK Android**. O APK é gravado ao lado da pasta do projeto. Para iPhone, o projeto inclui a integração de sensores e descrições de uso. A compilação, assinatura e instalação requerem validação em um Mac com Xcode.

## Precisão

O marcador aponta para o centro geográfico aproximado do edifício. A precisão depende do GPS, da bússola, da orientação e do campo de visão da câmera. O aplicativo usa altitude visual constante e uma projeção aproximada. A distância é calculada dos centros, em linha reta. O menor par no catálogo é Prédio 3–Prédio 4 (86,38 m). O local em que a gravação será feita deve ser escolhido em campo.

Modelo `map_pin.fbx` fornecido no enunciado da atividade. Coordenadas derivadas de © colaboradores do [OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL. Campus e identificação dos destinos: [UniAnchieta](https://anchieta.br/campus-professor-pedro-c-fornari/) e mapa do enunciado.
