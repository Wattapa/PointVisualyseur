using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class HandVisualizer : MonoBehaviour
{
    public GameObject[] Points => points;

    [Header("Références")]
    public CsvHandLoader loader;
    public GameObject pointPrefab;

    [Header("UI")]
    public TMP_Text labelText;
    public TMP_Text frameText;

    [Header("Lecture")]
    public float playbackSpeed = 30f; // images par seconde
    public bool autoPlay = false;     // lecture automatique activée/désactivée

    [Header("Conversion MediaPipe -> Unity")]
    public bool invertY = true;
    public bool invertZ = true;
    public float scale = 0.5f;        // échelle globale pour visualisation
    public Vector3 centerOffset = Vector3.zero; // décalage pour centrer la main
    public Vector3 rotationOffset = new Vector3(0, 180f, 0); // rotation de la main

    private GameObject[] points;
    private List<LineRenderer> lines = new List<LineRenderer>();
    private int currentFrame = 0;
    private float timeAccumulator = 0f;

    // Connexions MediaPipe Hands
    private readonly int[,] connections = new int[,]
    {
        {0,1},{1,2},{2,3},{3,4},     // pouce
        {0,5},{5,6},{6,7},{7,8},     // index
        {0,9},{9,10},{10,11},{11,12},// majeur
        {0,13},{13,14},{14,15},{15,16},// annulaire
        {0,17},{17,18},{18,19},{19,20}// auriculaire
    };

    // Couleurs par doigt (pouce, index, majeur, annulaire, auriculaire)
    private readonly Color[] fingerColors = new Color[]
    {
        Color.red, Color.green, Color.blue, Color.yellow, Color.magenta
    };

    void Awake()
    {
        if (loader == null)
        {
            Debug.LogError("CsvHandLoader manquant !");
            return;
        }

        // callback après chargement CSV
        loader.OnCsvLoaded = Init;
        loader.OnVideoChanged = ResetFrameIndex;
    }

    void Init()
    {
        Debug.Log("CSV chargé, initialisation du visualiseur...");

        if (loader.currentSequence.frames.Count == 0)
        {
            Debug.LogError("Aucune frame trouvée dans le CSV.");
            return;
        }

        // création des points
        points = new GameObject[21];
        for (int i = 0; i < 21; i++)
        {
            points[i] = Instantiate(pointPrefab, transform);
            points[i].name = $"Landmark_{i}";
            int fingerIndex = GetFingerIndex(i);
            var renderer = points[i].GetComponent<Renderer>();
            if (renderer != null)
                renderer.material.color = fingerColors[fingerIndex];
        }

        // création des lignes
        for (int i = 0; i < connections.GetLength(0); i++)
        {
            var line = new GameObject($"Line_{i}").AddComponent<LineRenderer>();
            line.transform.parent = transform;
            line.positionCount = 2;
            line.startWidth = 0.005f;
            line.endWidth = 0.005f;
            line.material = new Material(Shader.Find("Sprites/Default"));

            int fingerIndex = GetFingerIndex(connections[i, 0]);
            line.startColor = fingerColors[fingerIndex];
            line.endColor = fingerColors[fingerIndex];

            lines.Add(line);
        }

        UpdateFrame();
    }

    void Update()
    {
        if (loader == null || loader.currentSequence.frames.Count == 0) return;

        // navigation manuelle
        if (Input.GetKey(KeyCode.O))
        {
            autoPlay = false;
            currentFrame = (currentFrame + 1) % loader.currentSequence.frames.Count;
            UpdateFrame();
        } else if (Input.GetKey(KeyCode.L))
        {
            autoPlay = false;
            currentFrame = (currentFrame - 1 + loader.currentSequence.frames.Count) % loader.currentSequence.frames.Count;
            UpdateFrame();
        } else if (Input.GetKeyDown(KeyCode.I))
        {
            autoPlay = false;
            currentFrame = (currentFrame + 1) % loader.currentSequence.frames.Count;
            UpdateFrame();
        } else if (Input.GetKeyDown(KeyCode.K))
        {
            autoPlay = false;
            currentFrame = (currentFrame - 1 + loader.currentSequence.frames.Count) % loader.currentSequence.frames.Count;
            UpdateFrame();
        } else if (Input.GetKeyDown(KeyCode.Space))
        {
            autoPlay = !autoPlay;
        }

        // changement de vidéo
        if (Input.GetKeyDown(KeyCode.N)) // prochaine vidéo
        {
            ChangeVideo(1);
        } else if (Input.GetKeyDown(KeyCode.P)) // vidéo précédente
        {
            ChangeVideo(-1);
        }

        // lecture automatique
        if (autoPlay)
        {
            timeAccumulator += Time.deltaTime;
            float frameTime = 1f / playbackSpeed;
            while (timeAccumulator >= frameTime)
            {
                timeAccumulator -= frameTime;
                currentFrame = (currentFrame + 1) % loader.currentSequence.frames.Count;
                UpdateFrame();
            }
        }
    }

    void UpdateFrame()
    {
        var frame = loader.currentSequence.frames[currentFrame];

        Vector3[] converted = new Vector3[21];
        for (int i = 0; i < 21; i++)
            converted[i] = ConvertLandmark(frame.landmarks[i]);

        // appliquer rotation + position
        Quaternion rot = Quaternion.Euler(rotationOffset);

        for (int i = 0; i < 21; i++)
            points[i].transform.localPosition = rot * converted[i];

        for (int i = 0; i < connections.GetLength(0); i++)
        {
            int a = connections[i, 0];
            int b = connections[i, 1];
            lines[i].SetPosition(0, rot * converted[a]);
            lines[i].SetPosition(1, rot * converted[b]);
        }

        if (labelText != null)
            labelText.text = $"Video : {loader.currentSequence.frames[currentFrame].label}";

        if (frameText != null)
            frameText.text = $"Frame : {loader.currentSequence.frames[currentFrame].frameIndex}";
    }

    Vector3 ConvertLandmark(Vector3 mpLandmark)
    {
        float x = mpLandmark.x;
        float y = invertY ? -mpLandmark.y : mpLandmark.y;
        float z = invertZ ? mpLandmark.z : -mpLandmark.z;

        return new Vector3(x, y, z) * scale + centerOffset;
    }

    int GetFingerIndex(int landmarkIndex)
    {
        if (landmarkIndex == 0) return 0;
        else if (landmarkIndex >= 1 && landmarkIndex <= 4) return 0;
        else if (landmarkIndex >= 5 && landmarkIndex <= 8) return 1;
        else if (landmarkIndex >= 9 && landmarkIndex <= 12) return 2;
        else if (landmarkIndex >= 13 && landmarkIndex <= 16) return 3;
        else return 4;
    }

    void ResetFrameIndex()
    {
        currentFrame = 0;
        UpdateFrame();
    }

    void ChangeVideo(int direction)
    {
        var labels = loader.GetAllLabels();
        if (labels.Count == 0) return;

        int currentIndex = labels.IndexOf(loader.currentLabel);
        int nextIndex = (currentIndex + direction + labels.Count) % labels.Count;

        loader.SetVideo(labels[nextIndex]);
        Debug.Log($"-> Vidéo changée : {loader.currentLabel}");
    }

}
