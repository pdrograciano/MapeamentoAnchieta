#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class ConfiguracaoIOS
{
    [PostProcessBuild]
    public static void Configurar(BuildTarget target, string output)
    {
        if (target != BuildTarget.iOS) return;
        var project = new PBXProject();
        string path = PBXProject.GetPBXProjectPath(output);
        project.ReadFromFile(path);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "CoreMotion.framework", false);
        project.WriteToFile(path);
        var plist = new PlistDocument();
        path = Path.Combine(output, "Info.plist");
        plist.ReadFromFile(path);
        plist.root.SetString("NSMotionUsageDescription", "Alinha os pinos à direção da câmera.");
        plist.WriteToFile(path);
    }
}
#endif
