using DungeonMasterToolkit.Common.Logging;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace DungeonMasterToolkit.Common.Config
{
    public abstract class ConfigFile
    {
        protected abstract void SetAsInstance();

        public static void Setup<T>(string configFilePath) where T : ConfigFile, new()
        {
            Log.Info($"Initializing server configuration from file at path [{configFilePath}], type [{typeof(T)}]");

            if (false == File.Exists(configFilePath))
            {
                Log.Warn($"Could not find configuration file at path [{configFilePath}]. It is now being created from default...");
                CreateXMLConfigFromTemplate<T>(configFilePath);
            }

            var config = Deserialize<T>(configFilePath);
            config.SetAsInstance();
        }

        private static T Deserialize<T>(string configFilePath) where T : ConfigFile, new()
        {
            var xDoc = new XmlDocument();
            xDoc.Load(configFilePath);
            var xml = xDoc.InnerXml;

            Log.Info("Deserializing configuration");
            var readerSettings = new XmlReaderSettings();
            readerSettings.ConformanceLevel = ConformanceLevel.Document;

            using (var sr = new StringReader(xml))
            using (var reader = XmlReader.Create(sr))
            {
                var serializer = new XmlSerializer(typeof(T));
                return (T)serializer.Deserialize(reader)!;
            }
        }

        private static void CreateXMLConfigFromTemplate<T>(string configFilePath) where T : ConfigFile, new()
        {
            XmlWriterSettings writerSettings = new();
            writerSettings.Encoding = Encoding.UTF8;
            writerSettings.NewLineChars = Environment.NewLine;
            writerSettings.ConformanceLevel = ConformanceLevel.Document;
            writerSettings.Indent = true;
            using (var file = File.OpenWrite(configFilePath))
            using (var writer = XmlWriter.Create(file, writerSettings))
            {
                var serializer = new XmlSerializer(typeof(T));
                serializer.Serialize(new EndTagXMLWriter(writer), new T());
            }
        }
    }
}

