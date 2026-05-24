using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TorrijaManager : MonoBehaviour
{
    public enum PanEstado { Seco, Mojado, Rebozado, Frito, Dulce, Torrija }

    [Header("Estado de la Receta")]
    public PanEstado estadoActual = PanEstado.Seco;
    public bool sartenLista = false;
    public bool mezclaDulce = false;

    [Header("Modelos Transformables (Pan)")]
    public GameObject panSeco;
    public GameObject panMojado;
    public GameObject panRebozado;
    public GameObject panFrito;
    public GameObject panDulce;
    public GameObject modeloTorrija;

    [Header("Modelos de Ingredientes Base")]
    public GameObject modLeche;
    public GameObject modAceite;
    public GameObject modCanela;
    public GameObject modAzucar;
    public GameObject modHuevo;

    [Header("Fusiones Independientes")]
    public GameObject modeloSartenLista;
    public GameObject modeloMezclaDulce;

    [Header("Efectos Especiales (VFX y SFX)")]
    public ParticleSystem particulasFusion;
    public AudioClip sonidoFusion;
    public AudioSource reproductorAudio;

    [Header("Interfaz de Usuario")]
    public TextMeshProUGUI textoReceta;
    public GameObject panelInformacion;
    public TextMeshProUGUI textoInformacion;

    [Header("Interfaz de Comanda")]
    public TextMeshProUGUI textoRecibo;

    [Header("Configuración de la Animación")]
    public Transform[] rutaAnimacion;
    public float velocidadAnimacion = 2.0f;
    public float alturaVuelo = 0.15f;

    private Coroutine corrutinaBucle = null;
    private Vector3 posicionOriginalTorrija;

    private Transform[] padresOriginalesBucle;
    private GameObject[] panesFasesBucle;
    private Quaternion[] rotacionesLocalesBucle;

    private Dictionary<string, bool> targetsVisibles = new Dictionary<string, bool>();
    private bool animando = false;
    private bool informacionActiva = false;

    // Inicializa las variables y actualiza el estado visual al arrancar la aplicación.
    void Start()
    {
        string[] nombres = { "pan", "plato", "sarten", "bandeja", "aceite", "huevo", "canela", "azucar", "leche" };
        foreach (string n in nombres) targetsVisibles[n] = false;

        if (modeloTorrija != null)
            posicionOriginalTorrija = modeloTorrija.transform.localPosition;

        if (panelInformacion != null) panelInformacion.SetActive(informacionActiva);

        ActualizarModelosEstaticos();
        ActualizarTicketUI();
        ActualizarMensajeReceta();
    }

    // Gestiona la entrada del usuario para mostrar información o activar las animaciones.
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            informacionActiva = !informacionActiva;
            if (panelInformacion != null) panelInformacion.SetActive(informacionActiva);
        }

        if (!animando)
        {
            if (estadoActual == PanEstado.Torrija)
            {
                if (Input.GetKeyDown(KeyCode.A))
                {
                    if (corrutinaBucle == null)
                        corrutinaBucle = StartCoroutine(RutinaBucleInfinito());
                }
                else if (Input.GetKeyUp(KeyCode.A))
                {
                    if (corrutinaBucle != null)
                    {
                        StopCoroutine(corrutinaBucle);
                        corrutinaBucle = null;
                    }
                    RestaurarDespuesDelBucle();
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.A))
                {
                    ComprobarBotonA_ParaFusionar();
                }
            }
        }
    }

    // Registra la detección de un nuevo activador y actualiza la lógica de la escena.
    public void TargetEncontrado(string nombre)
    {
        nombre = nombre.ToLower().Replace("activador", "").Trim();
        if (targetsVisibles.ContainsKey(nombre))
        {
            targetsVisibles[nombre] = true;
            if (!animando && corrutinaBucle == null) ActualizarModelosEstaticos();
            ActualizarTicketUI();
            ActualizarMensajeReceta();
        }
    }

    // Registra la pérdida de un activador en cámara y actualiza la lógica de la escena.
    public void TargetPerdido(string nombre)
    {
        nombre = nombre.ToLower().Replace("activador", "").Trim();
        if (targetsVisibles.ContainsKey(nombre))
        {
            targetsVisibles[nombre] = false;
            if (!animando && corrutinaBucle == null) ActualizarModelosEstaticos();
            ActualizarTicketUI();
            ActualizarMensajeReceta();
        }
    }

    // Corrutina que gestiona el movimiento, la rotación fluida y el desfase de altura durante el bucle final.
    IEnumerator RutinaBucleInfinito()
    {
        if (rutaAnimacion == null || rutaAnimacion.Length < 5) yield break;

        OcultarTodosLosPanes();

        panesFasesBucle = new GameObject[] { panSeco, panMojado, panRebozado, panFrito, panDulce, modeloTorrija };
        padresOriginalesBucle = new Transform[panesFasesBucle.Length];
        rotacionesLocalesBucle = new Quaternion[panesFasesBucle.Length];

        for (int k = 0; k < panesFasesBucle.Length; k++)
        {
            if (panesFasesBucle[k] != null)
            {
                rotacionesLocalesBucle[k] = panesFasesBucle[k].transform.localRotation;
                padresOriginalesBucle[k] = panesFasesBucle[k].transform.parent;
                panesFasesBucle[k].transform.SetParent(null);
            }
        }

        while (true)
        {
            if (modeloSartenLista != null && EsVisible("sarten")) ForzarVisibilidadVuforia(modeloSartenLista, true);
            if (modeloMezclaDulce != null && EsVisible("azucar")) ForzarVisibilidadVuforia(modeloMezclaDulce, true);
            if (modHuevo != null && EsVisible("huevo")) ForzarVisibilidadVuforia(modHuevo, true);

            for (int i = 0; i < 5; i++)
            {
                GameObject panMoviendose = panesFasesBucle[i];
                GameObject panTransformado = panesFasesBucle[i + 1];
                Transform destino = rutaAnimacion[i];

                if (destino == null || panMoviendose == null || panTransformado == null) continue;

                Vector3 puntoDestinoActual = destino.position + Vector3.up * alturaVuelo;
                Vector3 puntoInicioActual = (i == 0) ? puntoDestinoActual : (rutaAnimacion[i - 1].position + Vector3.up * alturaVuelo);

                Quaternion rotInicio = panMoviendose.transform.rotation;

                panMoviendose.transform.position = puntoInicioActual;
                panMoviendose.SetActive(true);

                float t = 0;
                float duracionVuelo = 1.0f;

                while (t < duracionVuelo)
                {
                    t += Time.deltaTime * velocidadAnimacion;
                    float porcentaje = Mathf.Min(t / duracionVuelo, 1f);

                    Vector3 destinoDinamico = destino.position + Vector3.up * alturaVuelo;
                    Vector3 inicioDinamico = (i == 0) ? destinoDinamico : (rutaAnimacion[i - 1].position + Vector3.up * alturaVuelo);
                    panMoviendose.transform.position = Vector3.Lerp(inicioDinamico, destinoDinamico, porcentaje);

                    Quaternion rotDestinoDinamico = destino.rotation * rotacionesLocalesBucle[i + 1];
                    panMoviendose.transform.rotation = Quaternion.Lerp(rotInicio, rotDestinoDinamico, porcentaje);

                    if (modeloMezclaDulce != null && EsVisible("azucar")) ForzarVisibilidadVuforia(modeloMezclaDulce, true);

                    yield return null;
                }

                panMoviendose.SetActive(false);
                panTransformado.transform.position = destino.position + Vector3.up * alturaVuelo;
                panTransformado.transform.rotation = destino.rotation * rotacionesLocalesBucle[i + 1];
                panTransformado.SetActive(true);

                yield return new WaitForSeconds(0.6f);

                if (i < 4)
                {
                    panTransformado.SetActive(false);
                }
            }

            yield return new WaitForSeconds(1.5f);
            if (modeloTorrija != null) modeloTorrija.SetActive(false);
        }
    }

    // Restablece la jerarquía y devuelve los objetos a su estado inicial tras cancelar el bucle.
    void RestaurarDespuesDelBucle()
    {
        if (panesFasesBucle != null && padresOriginalesBucle != null)
        {
            for (int k = 0; k < panesFasesBucle.Length; k++)
            {
                if (panesFasesBucle[k] != null && padresOriginalesBucle[k] != null)
                {
                    panesFasesBucle[k].transform.SetParent(padresOriginalesBucle[k]);
                }
            }
        }

        OcultarTodosLosPanes();
        if (modeloTorrija != null) modeloTorrija.transform.localPosition = posicionOriginalTorrija;

        ActualizarModelosEstaticos();
        ActualizarTicketUI();
        ActualizarMensajeReceta();
    }

    // Desactiva todos los modelos 3D relacionados con el pan.
    void OcultarTodosLosPanes()
    {
        if (panSeco) panSeco.SetActive(false);
        if (panMojado) panMojado.SetActive(false);
        if (panRebozado) panRebozado.SetActive(false);
        if (panFrito) panFrito.SetActive(false);
        if (panDulce) panDulce.SetActive(false);
        if (modeloTorrija) modeloTorrija.SetActive(false);
    }

    // Evalúa las condiciones actuales en la mesa y ejecuta la animación de transformación correspondiente.
    void ComprobarBotonA_ParaFusionar()
    {
        if (!sartenLista && EsVisible("sarten") && EsVisible("aceite"))
        {
            StartCoroutine(AnimarFusion(new GameObject[] { modAceite }, modeloSartenLista, estadoActual, false));
            sartenLista = true;
            return;
        }

        if (!mezclaDulce && EsVisible("azucar") && EsVisible("canela"))
        {
            StartCoroutine(AnimarFusion(new GameObject[] { modAzucar, modCanela }, modeloMezclaDulce, estadoActual, false));
            mezclaDulce = true;
            return;
        }

        if (estadoActual == PanEstado.Seco && EsVisible("pan") && EsVisible("leche") && EsVisible("bandeja"))
        {
            StartCoroutine(AnimarFusion(new GameObject[] { panSeco, modLeche }, panMojado, PanEstado.Mojado, true));
        }
        else if (estadoActual == PanEstado.Mojado && EsVisible("bandeja") && EsVisible("huevo"))
        {
            StartCoroutine(AnimarFusion(new GameObject[] { panMojado }, panRebozado, PanEstado.Rebozado, true));
        }
        else if (estadoActual == PanEstado.Rebozado && EsVisible("huevo") && EsVisible("sarten") && sartenLista)
        {
            StartCoroutine(AnimarFusion(new GameObject[] { panRebozado }, panFrito, PanEstado.Frito, true));
        }
        else if (estadoActual == PanEstado.Frito && EsVisible("sarten") && EsVisible("azucar") && mezclaDulce)
        {
            StartCoroutine(AnimarFusion(new GameObject[] { panFrito }, panDulce, PanEstado.Dulce, true));
        }
        else if (estadoActual == PanEstado.Dulce && EsVisible("plato"))
        {
            StartCoroutine(AnimarFusion(new GameObject[] { panDulce }, modeloTorrija, PanEstado.Torrija, true));
        }
    }

    // Corrutina que mezcla los ingredientes mediante traslación, escalado y oscurecimiento de materiales.
    IEnumerator AnimarFusion(GameObject[] ingredientesAMover, GameObject resultadoFinal, PanEstado nuevoEstado, bool cambiaEstadoPan)
    {
        if (resultadoFinal == null) yield break;

        animando = true;
        float duracionAnimacion = 1.0f;
        float tiempo = 0f;

        Vector3[] posOriginales = new Vector3[ingredientesAMover.Length];
        Vector3[] escOriginales = new Vector3[ingredientesAMover.Length];

        Renderer[][] renderersList = new Renderer[ingredientesAMover.Length][];
        Color[][] coloresOriginales = new Color[ingredientesAMover.Length][];

        for (int i = 0; i < ingredientesAMover.Length; i++)
        {
            if (ingredientesAMover[i] != null)
            {
                posOriginales[i] = ingredientesAMover[i].transform.localPosition;
                escOriginales[i] = ingredientesAMover[i].transform.localScale;

                renderersList[i] = ingredientesAMover[i].GetComponentsInChildren<Renderer>(true);
                coloresOriginales[i] = new Color[renderersList[i].Length];
                for (int r = 0; r < renderersList[i].Length; r++)
                {
                    if (renderersList[i][r].material.HasProperty("_Color"))
                        coloresOriginales[i][r] = renderersList[i][r].material.color;
                }
            }
        }

        Vector3 posicionDestino = resultadoFinal.transform.position;

        while (tiempo < duracionAnimacion)
        {
            tiempo += Time.deltaTime;
            float porcentaje = tiempo / duracionAnimacion;

            for (int i = 0; i < ingredientesAMover.Length; i++)
            {
                if (ingredientesAMover[i] != null)
                {
                    ingredientesAMover[i].transform.position = Vector3.Lerp(ingredientesAMover[i].transform.position, posicionDestino, porcentaje);
                    ingredientesAMover[i].transform.localScale = Vector3.Lerp(escOriginales[i], Vector3.zero, porcentaje);

                    if (renderersList[i] != null)
                    {
                        for (int r = 0; r < renderersList[i].Length; r++)
                        {
                            if (renderersList[i][r].material.HasProperty("_Color"))
                                renderersList[i][r].material.color = Color.Lerp(coloresOriginales[i][r], Color.black, porcentaje);
                        }
                    }
                }
            }
            yield return null;
        }

        for (int i = 0; i < ingredientesAMover.Length; i++)
        {
            if (ingredientesAMover[i] != null)
            {
                ForzarVisibilidadVuforia(ingredientesAMover[i], false);
                ingredientesAMover[i].transform.localPosition = posOriginales[i];
                ingredientesAMover[i].transform.localScale = escOriginales[i];

                if (renderersList[i] != null)
                {
                    for (int r = 0; r < renderersList[i].Length; r++)
                    {
                        if (renderersList[i][r].material.HasProperty("_Color"))
                            renderersList[i][r].material.color = coloresOriginales[i][r];
                    }
                }
            }
        }

        if (cambiaEstadoPan) estadoActual = nuevoEstado;

        if (particulasFusion != null)
        {
            particulasFusion.transform.position = posicionDestino;
            particulasFusion.Play();
        }
        if (sonidoFusion != null && reproductorAudio != null)
        {
            reproductorAudio.PlayOneShot(sonidoFusion);
        }

        ForzarVisibilidadVuforia(resultadoFinal, true);

        animando = false;
        ActualizarModelosEstaticos();
        ActualizarTicketUI();
        ActualizarMensajeReceta();
    }

    // Activa o desactiva de forma segura los GameObjects y sus renderizadores asociados.
    void ForzarVisibilidadVuforia(GameObject obj, bool mostrar)
    {
        if (obj == null) return;
        obj.SetActive(mostrar);
        if (mostrar)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers) r.enabled = true;
        }
    }

    // Gestiona la visibilidad de todos los elementos estáticos basándose en el estado de la receta.
    void ActualizarModelosEstaticos()
    {
        if (animando) return;

        ForzarVisibilidadVuforia(panSeco, estadoActual == PanEstado.Seco && EsVisible("pan"));
        ForzarVisibilidadVuforia(panMojado, estadoActual == PanEstado.Mojado && EsVisible("bandeja"));
        ForzarVisibilidadVuforia(panRebozado, estadoActual == PanEstado.Rebozado && EsVisible("huevo"));
        ForzarVisibilidadVuforia(panFrito, estadoActual == PanEstado.Frito && EsVisible("sarten"));
        ForzarVisibilidadVuforia(panDulce, estadoActual == PanEstado.Dulce && EsVisible("azucar"));
        ForzarVisibilidadVuforia(modeloTorrija, estadoActual == PanEstado.Torrija && EsVisible("plato"));

        ForzarVisibilidadVuforia(modLeche, estadoActual < PanEstado.Mojado && EsVisible("leche"));
        ForzarVisibilidadVuforia(modHuevo, EsVisible("huevo"));
        ForzarVisibilidadVuforia(modAceite, !sartenLista && EsVisible("aceite"));
        ForzarVisibilidadVuforia(modCanela, !mezclaDulce && EsVisible("canela"));
        ForzarVisibilidadVuforia(modAzucar, !mezclaDulce && estadoActual < PanEstado.Dulce && EsVisible("azucar"));

        ForzarVisibilidadVuforia(modeloSartenLista, sartenLista && EsVisible("sarten"));
        ForzarVisibilidadVuforia(modeloMezclaDulce, mezclaDulce && estadoActual < PanEstado.Dulce && EsVisible("azucar"));
    }

    // Analiza los objetos presentes en cámara para mostrar si faltan ingredientes o utensilios.
    void ActualizarMensajeReceta()
    {
        if (textoReceta != null)
        {
            if (estadoActual == PanEstado.Torrija)
            {
                textoReceta.text = "Receta completa";
                return;
            }

            int ing = 0, ut = 0;
            string[] ingNames = { "pan", "leche", "huevo", "aceite", "azucar", "canela" };
            string[] utNames = { "bandeja", "sarten", "plato" };

            foreach (string s in ingNames) if (EsVisible(s)) ing++;
            foreach (string s in utNames) if (EsVisible(s)) ut++;

            if (ing == 6 && ut == 3) textoReceta.text = "Receta completa";
            else if (ing == 6) textoReceta.text = "Faltan utensilios";
            else if (ut == 3) textoReceta.text = "Faltan ingredientes";
            else textoReceta.text = "Faltan elementos";
        }
    }

    // Compone y actualiza el texto de la interfaz lateral mostrando las acciones completadas y objetos en cámara.
    void ActualizarTicketUI()
    {
        if (textoRecibo == null) return;

        string ticket = "<align=center><b>--- COMANDA ---</b></align>\n\n";
        ticket += "<b>PASOS DE LA RECETA:</b>\n";
        ticket += sartenLista ? "<s><color=#777777>• Preparar sartén con aceite</color></s>\n" : "• Preparar sartén con aceite\n";
        ticket += mezclaDulce ? "<s><color=#777777>• Mezclar azúcar y canela</color></s>\n" : "• Mezclar azúcar y canela\n";
        ticket += estadoActual >= PanEstado.Mojado ? "<s><color=#777777>• Mojar pan en leche</color></s>\n" : "• Mojar pan en leche\n";
        ticket += estadoActual >= PanEstado.Rebozado ? "<s><color=#777777>• Rebozar pan en huevo</color></s>\n" : "• Rebozar pan en huevo\n";
        ticket += estadoActual >= PanEstado.Frito ? "<s><color=#777777>• Freír pan en sartén</color></s>\n" : "• Freír pan en sartén\n";
        ticket += estadoActual >= PanEstado.Dulce ? "<s><color=#777777>• Endulzar pan</color></s>\n" : "• Endulzar pan\n";
        ticket += estadoActual == PanEstado.Torrija ? "<s><color=#777777>• Emplatar torrija</color></s>\n\n" : "• Emplatar torrija\n\n";

        ticket += "<b>RENDERIZANDO EN MESA:</b>\n";
        int elementosVisibles = 0;

        if (estadoActual == PanEstado.Torrija && EsVisible("plato")) { ticket += " • Torrija (Emplatada)\n"; elementosVisibles++; }
        else if (EsVisible("plato")) { ticket += " • Plato vacío\n"; elementosVisibles++; }

        if (estadoActual == PanEstado.Mojado && EsVisible("bandeja")) { ticket += " • Pan Mojado\n"; elementosVisibles++; }
        else if (estadoActual < PanEstado.Mojado && EsVisible("bandeja")) { ticket += " • Bandeja\n"; elementosVisibles++; }

        if (estadoActual == PanEstado.Rebozado && EsVisible("huevo")) { ticket += " • Pan Rebozado\n"; elementosVisibles++; }
        else if (EsVisible("huevo")) { ticket += " • Bol de Huevo\n"; elementosVisibles++; }

        if (estadoActual == PanEstado.Frito && EsVisible("sarten")) { ticket += " • Pan Frito\n"; elementosVisibles++; }
        else if (sartenLista && EsVisible("sarten")) { ticket += " • Sartén con Aceite\n"; elementosVisibles++; }
        else if (EsVisible("sarten")) { ticket += " • Sartén vacía\n"; elementosVisibles++; }

        if (!sartenLista && EsVisible("aceite")) { ticket += " • Botella de Aceite\n"; elementosVisibles++; }

        if (estadoActual == PanEstado.Dulce && EsVisible("azucar")) { ticket += " • Pan Dulce\n"; elementosVisibles++; }
        else if (mezclaDulce && estadoActual < PanEstado.Dulce && EsVisible("azucar")) { ticket += " • Mezcla Dulce\n"; elementosVisibles++; }
        else if (estadoActual < PanEstado.Dulce && EsVisible("azucar")) { ticket += " • Bol de Azúcar\n"; elementosVisibles++; }

        if (!mezclaDulce && EsVisible("canela")) { ticket += " • Bote de Canela\n"; elementosVisibles++; }
        if (estadoActual == PanEstado.Seco && EsVisible("pan")) { ticket += " • Pan Seco\n"; elementosVisibles++; }
        if (estadoActual < PanEstado.Mojado && EsVisible("leche")) { ticket += " • Cartón de Leche\n"; elementosVisibles++; }

        if (elementosVisibles == 0) ticket += " <i><color=#555555>(Esperando detectar...)</color></i>\n";

        textoRecibo.text = ticket;
    }

    // Comprueba en el diccionario interno si un activador está siendo enfocado por la cámara.
    bool EsVisible(string nombre)
    {
        return targetsVisibles.ContainsKey(nombre) && targetsVisibles[nombre];
    }
}