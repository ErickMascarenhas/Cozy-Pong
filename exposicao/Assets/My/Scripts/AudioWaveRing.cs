using UnityEngine;

public enum VisualStyle
{
    NeonWave = 0,
    SharpBars = 1,
    PulsingCircle = 2
}

public class AudioWaveRing : MonoBehaviour
{
    [Header("Referencias")]
    public AudioSource musicSource;
    [Header("Estilo Atual")]
    public VisualStyle currentStyle = VisualStyle.NeonWave;
    [Header("Configuracoes")]
    public float radius = 5f;
    public int pointsPerLine = 60;
    public float baseHeight = 1f;
    public float colorChangeSpeed = 0.1f;
    /// <summary>
    /// Saturacao e brilho das cores do espectro. Em 1,00 e 1,00 o ciclo de
    /// matiz sai no extremo de cada cor, o que le como neon e foi apontado
    /// como incomodo em teste. Os valores atuais mantem o mesmo arco-iris em
    /// tom pastel, e valem igualmente para as tres condicoes.
    /// </summary>
    [Range(0f, 1f)] public float colorSaturation = 0.55f;
    [Range(0f, 1f)] public float colorBrightness = 0.85f;
    [Range(1f, 3f)] public float frequencyCompression = 1.3f;
    public int maxFrequencyBand = 80;
    /// <summary>
    /// Linha que desenha a onda. Ela e uma circunferencia fechada, e nao mais
    /// dois arcos que se encontram: dois arcos deixam uma emenda onde a ponta
    /// de um nao coincide com a do outro, em altura e em espessura.
    /// </summary>
    [Header("Neon Wave")]
    public LineRenderer rightLine;
    /// <summary>Segundo arco do desenho antigo. Fica desligado.</summary>
    public LineRenderer leftLine;
    public float waveHeight = 5f;
    public float smoothSpeed = 15f;
    /// <summary>
    /// Giro do desenho em torno do centro, em graus por segundo. Visto de
    /// cima o giro e horario. Zero deixa parado.
    /// </summary>
    public float waveSpinDegreesPerSecond = 12f;
    [Header("Sharp Bars")]
    public GameObject barPrefab;
    public float maxBarHeight = 4f;
    public float barThickness = 0.1f;
    public float barSmoothSpeed = 25f;
    [Header("Pulsing Circle")]
    public LineRenderer circleLine;
    public int circlePoints = 120;
    public float pulseIntensity = 1.5f;
    public float circleRadius = 4f;
    public Vector3 circleOffset = new Vector3(0f, 1.5f, 4f);
    public float circleRotation = 90f;

    private float[] _leftSpectrum = new float[512];
    private float[] _rightSpectrum = new float[512];
    private float[] _smoothedLeftY;
    private float[] _smoothedRightY;
    private float[] _smoothedCircleY;
    private float[] _smoothedRingY;
    private float[] _ringTarget;
    private Vector3[] _ringPositions;

    // Pontos de cada lado que entram na media de cada ponto do anel.
    private const int RingBlurRadius = 4;

    // Ciclos da ondulacao ociosa numa volta completa. Inteiro, para que a
    // ondulacao tambem feche sobre si mesma.
    private const int IdleCycles = 8;
    private float _smoothedPulse;

    // Centro horizontal acompanhando um alvo, e a posicao original para voltar.
    private Transform _centerOn;
    private Vector3 _homePosition;
    private bool _homeSaved;
    private GameObject[] _rightBars;
    private GameObject[] _leftBars;
    private Material[] _rightBarMaterials;
    private Material[] _leftBarMaterials;

    private void Start()
    {
        _smoothedLeftY = new float[pointsPerLine];
        _smoothedRightY = new float[pointsPerLine];
        _smoothedCircleY = new float[circlePoints];
        _smoothedRingY = new float[RingPoints];
        _ringTarget = new float[RingPoints];
        _ringPositions = new Vector3[RingPoints];

        if (rightLine != null)
        {
            rightLine.positionCount = RingPoints;
            rightLine.useWorldSpace = false;
            rightLine.loop = true;
            // Juncoes arredondadas: sem elas, cada dobra da linha vira um bico.
            rightLine.numCornerVertices = 3;
            rightLine.widthCurve = AnimationCurve.Constant(0f, 1f, MeanWidth(rightLine.widthCurve));
        }

        if (circleLine != null)
        {
            circleLine.positionCount = circlePoints;
            circleLine.useWorldSpace = false;
            circleLine.loop = true;
        }
        CreatePhysicalBars();
        UpdateVisualMode();
    }

    /// <summary>
    /// Pontos da circunferencia: um a cada grau. Com os 120 de antes, cada
    /// trecho reto tinha 18 cm a 3,5 m de raio, e a onda saia serrilhada.
    /// </summary>
    private const int RingPoints = 360;

    /// <summary>
    /// Espessura media da curva configurada na cena. A curva afinava de uma
    /// ponta a outra de cada arco; numa circunferencia fechada isso viraria um
    /// degrau na emenda. A media preserva o peso visual do desenho.
    /// </summary>
    private static float MeanWidth(AnimationCurve curve)
    {
        if (curve == null || curve.length == 0) return 1f;
        const int samples = 16;
        float sum = 0f;
        for (int i = 0; i < samples; i++) sum += curve.Evaluate(i / (samples - 1f));
        return sum / samples;
    }

    private void CreatePhysicalBars()
    {
        _rightBars = new GameObject[pointsPerLine];
        _leftBars = new GameObject[pointsPerLine];
        _rightBarMaterials = new Material[pointsPerLine];
        _leftBarMaterials = new Material[pointsPerLine];
        float rightAngleStep = 120f / (pointsPerLine - 1);
        float leftAngleStep = 120f / (pointsPerLine - 1);
        for (int i = 0; i < pointsPerLine; i++)
        {
            if (barPrefab != null)
            {
                float rAngle = -60f + (i * rightAngleStep);
                _rightBars[i] = InstantiateBar(rAngle, "RightBar_" + i, out _rightBarMaterials[i]);

                float lAngle = 120f + (i * leftAngleStep);
                _leftBars[i] = InstantiateBar(lAngle, "LeftBar_" + i, out _leftBarMaterials[i]);
            }
        }
    }

    private GameObject InstantiateBar(float angle, string name, out Material mat)
    {
        GameObject bar = Instantiate(barPrefab, transform);
        bar.name = name;
        float rad = angle * Mathf.Deg2Rad;
        float x = Mathf.Cos(rad) * radius;
        float z = Mathf.Sin(rad) * radius;
        bar.transform.localPosition = new Vector3(x, baseHeight, z);
        bar.transform.LookAt(transform.position);
        bar.transform.localEulerAngles = new Vector3(0, bar.transform.localEulerAngles.y, 0);
        mat = bar.GetComponent<Renderer>().material;
        bar.SetActive(false);
        return bar;
    }

    /// <summary>
    /// Faz o centro do desenho acompanhar, no plano horizontal, a posicao do
    /// alvo, para que a onda fique a mesma distancia dele para todos os lados.
    /// A altura nao muda. Nulo devolve o desenho ao lugar da cena.
    /// </summary>
    public void CenterOn(Transform target)
    {
        if (target != null && !_homeSaved)
        {
            _homePosition = transform.position;
            _homeSaved = true;
        }
        _centerOn = target;
        if (target == null && _homeSaved)
        {
            transform.position = _homePosition;
            _homeSaved = false;
        }
        else if (target != null)
        {
            FollowCenter();
        }
    }

    private void LateUpdate()
    {
        if (_centerOn != null) FollowCenter();
    }

    private void FollowCenter()
    {
        Vector3 position = transform.position;
        position.x = _centerOn.position.x;
        position.z = _centerOn.position.z;
        transform.position = position;
    }

    public void SetVisualStyle(int styleIndex)
    {
        currentStyle = (VisualStyle)styleIndex;
        UpdateVisualMode();
    }

    private void UpdateVisualMode()
    {
        if (rightLine != null) rightLine.gameObject.SetActive(currentStyle == VisualStyle.NeonWave);
        if (leftLine != null) leftLine.gameObject.SetActive(false);

        if (circleLine != null) circleLine.gameObject.SetActive(currentStyle == VisualStyle.PulsingCircle);

        bool useBars = (currentStyle == VisualStyle.SharpBars);
        if (_rightBars != null && _rightBars.Length > 0 && _rightBars[0] != null)
        {
            for (int i = 0; i < pointsPerLine; i++)
            {
                if (_rightBars[i] != null) _rightBars[i].SetActive(useBars);
                if (_leftBars[i] != null) _leftBars[i].SetActive(useBars);
            }
        }
    }

    private void Update()
    {
        Color synchronizedColor = Color.HSVToRGB(Mathf.Repeat(Time.time * colorChangeSpeed, 1f),
                                                 colorSaturation, colorBrightness);

        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.GetSpectrumData(_leftSpectrum, 0, FFTWindow.BlackmanHarris);
            musicSource.GetSpectrumData(_rightSpectrum, 1, FFTWindow.BlackmanHarris);
        }
        else
        {
            System.Array.Clear(_leftSpectrum, 0, _leftSpectrum.Length);
            System.Array.Clear(_rightSpectrum, 0, _rightSpectrum.Length);
        }
        if (currentStyle == VisualStyle.NeonWave)
        {
            // O angulo cresce de +X para +Z, que visto de cima e o sentido
            // anti-horario; para girar no horario ele precisa diminuir. O
            // Repeat mantem o valor curto depois de vinte minutos ligado.
            float spin = -Mathf.Repeat(Time.time * waveSpinDegreesPerSecond, 360f);
            if (rightLine != null)
            {
                rightLine.startColor = synchronizedColor;
                rightLine.endColor = synchronizedColor;
                UpdateRing(rightLine, spin);
            }
        }
        else if (currentStyle == VisualStyle.SharpBars)
        {
            UpdateBars(_rightBars, _rightBarMaterials, _rightSpectrum, _smoothedRightY, synchronizedColor);
            UpdateBars(_leftBars, _leftBarMaterials, _leftSpectrum, _smoothedLeftY, synchronizedColor);
        }
        else if (currentStyle == VisualStyle.PulsingCircle)
        {
            if (circleLine != null)
            {
                circleLine.startColor = synchronizedColor;
                circleLine.endColor = synchronizedColor;
                UpdateFullCircle(circleLine, _leftSpectrum);
            }
        }
    }

    /// <summary>
    /// Desenha a onda como uma circunferencia fechada.
    ///
    /// A altura de cada ponto e funcao so do seu angulo na volta, e essa funcao
    /// e periodica: os graves ficam em dois pontos opostos, onde antes ficava o
    /// centro de cada arco, e os agudos a 90 graus deles, onde antes ficavam as
    /// pontas. O canal direito domina perto de um grave e o esquerdo perto do
    /// outro, com transicao suave entre eles. Como nao ha emenda, nao ha ponta
    /// que nao toque a outra.
    /// </summary>
    private void UpdateRing(LineRenderer line, float spin)
    {
        int count = _smoothedRingY.Length;
        if (line.positionCount != count) line.positionCount = count;
        float centerIndex = pointsPerLine / 2;
        for (int i = 0; i < count; i++)
        {
            float angle = 360f * i / count;
            float rad = angle * Mathf.Deg2Rad;

            // 0 junto aos graves, 1 a meio caminho entre eles.
            float fromLow = Mathf.Repeat(angle, 180f);
            float distance = Mathf.Min(fromLow, 180f - fromLow) / 90f;
            float band = Mathf.Min(Mathf.Pow(distance * centerIndex, frequencyCompression), maxFrequencyBand);

            float rightWeight = 0.5f + 0.5f * Mathf.Cos(rad);
            _ringTarget[i] = Mathf.Lerp(SampleBand(_leftSpectrum, band), SampleBand(_rightSpectrum, band), rightWeight) * waveHeight;
        }

        // Media com os vizinhos, dando a volta no anel: faixas vizinhas do
        // espectro oscilam de modo independente, e sem isso a onda vira dente
        // de serra entre um ponto e o seguinte.
        float lerp = Time.deltaTime * smoothSpeed;
        for (int i = 0; i < count; i++)
        {
            float sum = 0f, weights = 0f;
            for (int k = -RingBlurRadius; k <= RingBlurRadius; k++)
            {
                float w = RingBlurRadius + 1 - Mathf.Abs(k);
                sum += _ringTarget[(i + k + count) % count] * w;
                weights += w;
            }
            float rad = 2f * Mathf.PI * i / count;
            float idleWave = Mathf.Sin(Time.time * 2f + rad * IdleCycles) * 0.1f;
            _smoothedRingY[i] = Mathf.Lerp(_smoothedRingY[i], sum / weights + idleWave, lerp);

            float placed = spin * Mathf.Deg2Rad + rad;
            _ringPositions[i] = new Vector3(Mathf.Cos(placed) * radius, baseHeight + _smoothedRingY[i], Mathf.Sin(placed) * radius);
        }
        line.SetPositions(_ringPositions);
    }

    /// <summary>
    /// Amplitude numa posicao fracionaria do espectro, interpolando as duas
    /// faixas vizinhas. Sem isso, pontos vizinhos saltariam de faixa em faixa
    /// e a onda sairia em degraus.
    /// </summary>
    private static float SampleBand(float[] spectrum, float band)
    {
        int low = Mathf.Clamp((int)band, 0, spectrum.Length - 1);
        int high = Mathf.Min(low + 1, spectrum.Length - 1);
        return Mathf.Lerp(spectrum[low], spectrum[high], band - low);
    }

    private void UpdateBars(GameObject[] bars, Material[] mats, float[] spectrum, float[] smoothedY, Color syncColor)
    {
        if (bars == null || bars.Length == 0 || bars[0] == null) return;
        int centerIndex = pointsPerLine / 2;

        for (int i = 0; i < pointsPerLine; i++)
        {
            int distFromCenter = Mathf.Abs(i - centerIndex);
            int spectrumIndex = (int)Mathf.Pow(distFromCenter, frequencyCompression);
            if (spectrumIndex > maxFrequencyBand) spectrumIndex = maxFrequencyBand;

            float audioIntensity = spectrum[spectrumIndex] * maxBarHeight;
            float targetHeight = 0.1f + audioIntensity;
            smoothedY[i] = Mathf.Lerp(smoothedY[i], targetHeight, Time.deltaTime * barSmoothSpeed);

            bars[i].transform.localScale = new Vector3(barThickness, smoothedY[i], barThickness);
            bars[i].transform.localPosition = new Vector3(
                bars[i].transform.localPosition.x,
                baseHeight + (smoothedY[i] / 2f),
                bars[i].transform.localPosition.z
            );

            mats[i].color = syncColor;
        }
    }

    private void UpdateFullCircle(LineRenderer line, float[] spectrum)
    {
        float angleStep = 360f / circlePoints;
        float globalBassPulse = (spectrum[1] + spectrum[2] + spectrum[3]) * pulseIntensity;
        _smoothedPulse = Mathf.Lerp(_smoothedPulse, globalBassPulse, Time.deltaTime * smoothSpeed);
        float baseCircleRadius = circleRadius + _smoothedPulse;
        int halfPoints = circlePoints / 2;
        for (int i = 0; i < circlePoints; i++)
        {
            float rad = ((i * angleStep) + circleRotation) * Mathf.Deg2Rad;
            int mirrorI = i > halfPoints ? circlePoints - i : i;
            int spectrumIndex = (int)Mathf.Pow(mirrorI, frequencyCompression * 0.9f);
            if (spectrumIndex > maxFrequencyBand) spectrumIndex = maxFrequencyBand;
            float audioSpike = spectrum[spectrumIndex] * waveHeight;
            _smoothedCircleY[i] = Mathf.Lerp(_smoothedCircleY[i], audioSpike, Time.deltaTime * smoothSpeed);
            float finalPointRadius = baseCircleRadius + _smoothedCircleY[i];
            float x = Mathf.Cos(rad) * finalPointRadius;
            float y = Mathf.Sin(rad) * finalPointRadius;
            line.SetPosition(i, new Vector3(x + circleOffset.x, y + circleOffset.y, circleOffset.z));
        }
    }
}