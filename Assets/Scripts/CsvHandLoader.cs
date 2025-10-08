using System.IO;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using System;

[System.Serializable]
public class HandFrame
{
    public string label;
    public int frameIndex;
    public Vector3[] landmarks = new Vector3[21];
}

[System.Serializable]
public class HandSequence
{
    public List<HandFrame> frames = new List<HandFrame>();
}

public class CsvHandLoader : MonoBehaviour
{
    public string csvFileName = "A_droite.csv";
    public HandSequence sequence = new HandSequence();

    // Définir un événement ou callback à appeler quand le CSV est chargé
    public Action OnCsvLoaded;

    void Start()
    {
        LoadCSV(OnCsvLoaded);
    }

    public void LoadCSV(Action callback = null)
    {
        sequence.frames.Clear();
        string path = Path.Combine(Application.streamingAssetsPath, csvFileName);

        if (!File.Exists(path))
        {
            Debug.LogError($"Fichier CSV introuvable : {path}");
            return;
        }

        try
        {
            using (var reader = new StreamReader(path))
            {
                string headerLine = reader.ReadLine();
                if (string.IsNullOrEmpty(headerLine))
                {
                    Debug.LogWarning("Le fichier CSV semble vide ou sans header.");
                    return;
                }

                int lineNumber = 1;

                while (!reader.EndOfStream)
                {
                    lineNumber++;
                    string line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] values = line.Split(',');
                    if (values.Length < 65)
                    {
                        Debug.LogWarning($"Ligne {lineNumber} ignorée : {values.Length} colonnes au lieu de 65.");
                        continue;
                    }

                    var frame = new HandFrame();
                    frame.label = values[0];
                    if (!int.TryParse(values[1], out frame.frameIndex))
                    {
                        Debug.LogWarning($"Ligne {lineNumber} : frame_index invalide.");
                        continue;
                    }

                    for (int i = 0; i < 21; i++)
                    {
                        if (float.TryParse(values[2 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(values[3 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                            float.TryParse(values[4 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        {
                            frame.landmarks[i] = new Vector3(x, y, z);
                        } else
                        {
                            Debug.LogWarning($"Ligne {lineNumber} : erreur de parsing pour landmark {i}");
                            frame.landmarks[i] = Vector3.zero;
                        }
                    }

                    sequence.frames.Add(frame);
                }
            }

            Debug.Log($"Chargé {sequence.frames.Count} frames depuis {csvFileName}");

            // Appel du callback si défini
            callback?.Invoke();
        } catch (Exception ex)
        {
            Debug.LogError($"Erreur lecture CSV : {ex.Message}");
        }
    }
}
