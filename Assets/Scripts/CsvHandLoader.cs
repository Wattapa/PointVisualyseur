using System.IO;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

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
    public string csvFileName = "dataset.csv";

    // Liste des séquences groupées par label
    public Dictionary<string, HandSequence> groupedSequences = new Dictionary<string, HandSequence>();

    // Séquence actuellement utilisée
    public HandSequence currentSequence = new HandSequence();
    public string currentLabel = "";

    public Action OnCsvLoaded;
    public Action OnVideoChanged;

    void Start()
    {
        LoadCSV(OnCsvLoaded);
    }

    public void LoadCSV(Action callback = null)
    {
        groupedSequences.Clear();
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
                    if (!int.TryParse(values[5], out frame.frameIndex))
                        continue;

                    for (int i = 0; i < 21; i++)
                    {
                        if (float.TryParse(values[6 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(values[7 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                            float.TryParse(values[8 + i * 3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        {
                            frame.landmarks[i] = new Vector3(x, y, z);
                        } else
                        {
                            frame.landmarks[i] = Vector3.zero;
                        }
                    }

                    // Ajout à la séquence du label
                    if (!groupedSequences.ContainsKey(frame.label))
                        groupedSequences[frame.label] = new HandSequence();

                    groupedSequences[frame.label].frames.Add(frame);
                }
            }

            // Sélectionner la première vidéo par défaut
            if (groupedSequences.Count > 0)
            {
                currentLabel = groupedSequences.Keys.First();
                currentSequence = groupedSequences[currentLabel];
            }

            Debug.Log($"Chargé {groupedSequences.Count} vidéos depuis {csvFileName}");

            callback?.Invoke();
        } catch (Exception ex)
        {
            Debug.LogError($"Erreur lecture CSV : {ex.Message}");
        }
    }

    public void SetVideo(string label)
    {
        if (!groupedSequences.ContainsKey(label))
        {
            Debug.LogWarning($"Vidéo '{label}' introuvable.");
            return;
        }

        currentLabel = label;
        currentSequence = groupedSequences[label];
        Debug.Log($"Vidéo changée -> {label}");
        OnVideoChanged?.Invoke();
    }

    public List<string> GetAllLabels() => groupedSequences.Keys.ToList();
}
