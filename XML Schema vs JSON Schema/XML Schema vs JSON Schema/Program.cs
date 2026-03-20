using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Schema;
using Json.Schema;

namespace XML_Schema_vs_JSON_Schema
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            string baseDir = AppContext.BaseDirectory;

            string xsdPath = Path.Combine(baseDir, "Schemas", "hotel-reservation.xsd");
            string xmlValidPath = Path.Combine(baseDir, "Samples", "reservation-valid.xml");
            string xmlInvalidPath = Path.Combine(baseDir, "Samples", "reservation-invalid.xml");

            string jsonSchemaPath = Path.Combine(baseDir, "Schemas", "hotel-reservation.schema.json");
            string jsonValidPath = Path.Combine(baseDir, "Samples", "reservation-valid.json");
            string jsonInvalidPath = Path.Combine(baseDir, "Samples", "reservation-invalid.json");

            Console.WriteLine("=== XML валидиране на хотелска резервация ===");
            ValidateXml(xmlValidPath, xsdPath);
            ValidateXml(xmlInvalidPath, xsdPath);

            Console.WriteLine();
            Console.WriteLine("=== JSON валидиране на хотелска резервация ===");
            ValidateJson(jsonValidPath, jsonSchemaPath);
            ValidateJson(jsonInvalidPath, jsonSchemaPath);

            Console.WriteLine();
            Console.WriteLine("Натиснете Enter за изход...");
            Console.ReadLine();
        }

        static void ValidateXml(string xmlPath, string xsdPath)
        {
            Console.WriteLine($"\nФайл: {Path.GetFileName(xmlPath)}");

            var schemas = new XmlSchemaSet();
            schemas.Add("http://example.com/hotel", xsdPath);

            bool isValid = true;
            var messages = new List<string>();

            var settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                Schemas = schemas
            };

            settings.ValidationEventHandler += (sender, e) =>
            {
                isValid = false;
                messages.Add($"{e.Severity}: {e.Message}");
            };

            using var reader = XmlReader.Create(xmlPath, settings);
            try
            {
                while (reader.Read()) { }
            }
            catch (XmlException ex)
            {
                isValid = false;
                messages.Add($"XmlException: {ex.Message}");
            }

            if (isValid)
            {
                Console.WriteLine(" -> XML е валиден спрямо XSD.");
            }
            else
            {
                Console.WriteLine(" -> XML е НЕвалиден:");
                foreach (var m in messages)
                    Console.WriteLine("    - " + m);
            }
        }

        static void ValidateJson(string jsonPath, string schemaPath)
        {
            Console.WriteLine($"\nФайл: {Path.GetFileName(jsonPath)}");

            string schemaText = File.ReadAllText(schemaPath);
            var schema = JsonSchema.FromText(schemaText);

            string jsonText = File.ReadAllText(jsonPath);

            JsonNode? node;
            try
            {
                node = JsonNode.Parse(jsonText);
                if (node is null)
                {
                    Console.WriteLine(" -> JSON не може да се парсне (null).");
                    return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($" -> JSON не може да се парсне: {ex.Message}");
                return;
            }

            var options = new EvaluationOptions
            {
                OutputFormat = OutputFormat.List
            };

            EvaluationResults result = schema.Evaluate(node, options);

            if (result.IsValid)
            {
                Console.WriteLine(" -> JSON е валиден спрямо JSON Schema.");
            }
            else
            {
                Console.WriteLine(" -> JSON е НЕвалиден:");
                PrintEvaluationResults(result, "    ");
            }
        }


        static void PrintEvaluationResults(EvaluationResults results, string indent)
        {
            if (results.Errors != null)
            {
                foreach (var error in results.Errors)
                {
                    Console.WriteLine($"{indent}- {results.InstanceLocation}: {error.Value}");
                }
            }

            if (results.Details != null)
            {
                foreach (var detail in results.Details)
                {
                    if (!detail.IsValid || (detail.Errors != null && detail.Errors.Count > 0))
                    {
                        PrintEvaluationResults(detail, indent + "  ");
                    }
                }
            }
        }

    }
}
