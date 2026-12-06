using UnityEditor;

namespace EasyFramework.Editor
{
    public class SSHUploader : ToolBase<SSHUploader>
    {
        public override int Order => ToolOrder.SSHUploader;

        protected override void OnSelfExecute() => SSHUploaderUtility.Upload(SSHUploaderSettings.Instance);

        [MenuItem("EasyFramework/Tools/SSHUploader - Execute", priority = ToolOrder.SSHUploader)]
        public static void MenuItem() => Instance.Execute();
    }
}
