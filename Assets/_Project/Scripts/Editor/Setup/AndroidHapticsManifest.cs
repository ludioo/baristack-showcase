#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace Baristack.Editor.Setup
{
    internal sealed class AndroidHapticsManifest : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.VIBRATE";

        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var document = XDocument.Load(manifestPath);
            var name = XName.Get("name", "http://schemas.android.com/apk/res/android");
            var manifest = document.Root;
            if (!manifest.Elements("uses-permission").Any(element => (string)element.Attribute(name) == Permission))
            {
                manifest.AddFirst(new XElement("uses-permission", new XAttribute(name, Permission)));
                document.Save(manifestPath);
            }
        }
    }
}
#endif
