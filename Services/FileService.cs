using GraphicRedaktor.Figures;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Xml;

namespace GraphicRedaktor.Services
{
    public class FileService
    {
        public void SaveToFile(string filePath, List<DrawingShape> shapes, int canvasWidth, int canvasHeight)
        {
            using (var writer = XmlWriter.Create(filePath, new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("VectorDrawing");
                writer.WriteAttributeString("Version", "1.0");
                writer.WriteAttributeString("CanvasWidth", canvasWidth.ToString());
                writer.WriteAttributeString("CanvasHeight", canvasHeight.ToString());

                foreach (var shape in shapes)
                {
                    shape.SaveToXml(writer);
                }

                writer.WriteEndElement();
                writer.WriteEndDocument();
            }
        }

        public List<DrawingShape> LoadFromFile(string filePath)
        {
            var shapes = new List<DrawingShape>();

            var doc = new XmlDocument();
            doc.Load(filePath);

            var rootNode = doc.DocumentElement;
            if (rootNode?.Name != "VectorDrawing")
                throw new Exception("Неверный формат файла");

            foreach (XmlNode shapeNode in rootNode.ChildNodes)
            {
                if (shapeNode.Name == "Shape")
                {
                    var shape = DrawingShape.LoadFromXml(shapeNode);
                    if (shape != null)
                    {
                        shapes.Add(shape);
                    }
                }
            }

            return shapes;
        }

        public string ShowSaveDialog()
        {
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "Vector Drawing (*.vecdraw)|*.vecdraw|XML File (*.xml)|*.xml";
                saveDialog.DefaultExt = ".vecdraw";

                return saveDialog.ShowDialog() == DialogResult.OK ? saveDialog.FileName : null;
            }
        }

        public string ShowOpenDialog()
        {
            using (var openDialog = new OpenFileDialog())
            {
                openDialog.Filter = "Vector Drawing (*.vecdraw)|*.vecdraw|XML File (*.xml)|*.xml|Все файлы (*.*)|*.*";
                openDialog.DefaultExt = ".vecdraw";

                return openDialog.ShowDialog() == DialogResult.OK ? openDialog.FileName : null;
            }
        }
    }
}