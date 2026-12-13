using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GeometriaFactory.Contracts.Accounts;
using GeometriaFactory.Contracts.Ai;
using GeometriaFactory.Contracts.Errors;
using GeometriaFactory.Contracts.Service;
using GeometriaFactory.Contracts.Works;

namespace GeometriaFactory.Web.Integration;

/// <summary>
/// La ÚNICA salida del front hacia el servicio de datos (`Web/05` §3.1 capa 3, y §3.2 punto 3).
/// </summary>
/// <remarks>
/// Si aparece una segunda salida, `RA-01` —la sesión interactiva no llega al servicio de datos—
/// se queda sin un lugar donde verificarse. La dirección base llega por configuración
/// (`ApiBaseUrl`) y se inyecta en el <see cref="HttpClient"/>: acá no hay ninguna dirección escrita.
///
/// TODO LO QUE ESTA CLASE HACE OCURRE DEL LADO DEL SERVIDOR de la pieza pública. Es lo que hace
/// que la credencial de sesión no tenga por dónde llegar al navegador: quien la adjunta es este
/// código, en el mismo proceso donde vive el estado del circuito.
///
/// NINGÚN MENSAJE QUE ESTA CLASE DEVUELVE LLEVA LA DIRECCIÓN DEL SERVICIO (RA-03). Las
/// excepciones de transporte se convierten en el error de servicio no disponible del contrato,
/// con el texto de la maqueta, y no se propagan.
/// </remarks>
public sealed class DataServiceClient
{
    /// <summary>
    /// Ruta del punto de salud `A-16`, derivada por `Definicion-Superficie-HTTP.md` §3.
    /// Es la misma constante que `GeometriaFactory.Api.Endpoints.HealthEndpoint.Route`, y los dos
    /// lados se mueven juntos cuando el punto de control cierre `A-4` / `Api BT-07` (riesgo `R-04`).
    /// </summary>
    private const string HealthPath = "salud";

    /// <summary>
    /// El prefijo de versión del contrato REST, `v1/`, que se antepone a **toda** ruta del contrato
    /// y a ninguna otra (`ADR-00010`). Es la misma cifra que
    /// `GeometriaFactory.Api.Endpoints.ContractRoutePrefix.Major`, escrita acá porque esta pieza
    /// no referencia al servicio (`Web ADR-07`) y porque la versión la conoce **el cliente**, no la
    /// dirección: `ApiBaseUrl` sigue siendo el anfitrión, así que estrenar un `MAJOR` es un cambio
    /// de código de esta clase —que compila contra el ensamblado de contratos y se despliega junto
    /// con el servicio— y no de la configuración de quien despliega.
    /// </summary>
    /// <remarks>
    /// `HealthPath` NO LO LLEVA, y es la única: el punto de salud es del arranque y no del
    /// contrato. El motivo entero está en `ContractRoutePrefix` del servicio.
    /// </remarks>
    private const string ContractPrefix = "v1/";

    /// <summary>
    /// Ruta del punto de aprovisionamiento `A-17`, derivada por `Definicion-Superficie-HTTP.md`
    /// §3. Es la misma constante que `GeometriaFactory.Api.Endpoints.AccountEndpoints`
    /// `ProvisioningStateRoute`, sin la barra inicial porque acá la dirección base la pone la
    /// configuración.
    /// </summary>
    private const string ProvisioningPath = ContractPrefix + "aprovisionamiento";

    /// <summary>Ruta del punto de canje `A-01`. Declarada por el intake §17.5.P.3.</summary>
    private const string TokenPath = ContractPrefix + "auth/token";

    /// <summary>Ruta del punto de configuración `A-03`. [derivado]</summary>
    private const string AdministratorSetupPath = ContractPrefix + "cuentas/administrador";

    /// <summary>Ruta del punto de cambio de la contraseña propia `A-05`. [derivado]</summary>
    private const string OwnPasswordPath = ContractPrefix + "cuenta/contrasena";

    /// <summary>
    /// Ruta del alta de cuenta `A-02` y raíz del listado `A-06`, del cambio de situación `A-07`,
    /// de la baja `A-08` y del reseteo `A-09`. Es la misma constante que
    /// `GeometriaFactory.Api.Endpoints.CommissionAccountEndpoints.AccountsRoute`, sin la barra
    /// inicial porque acá la dirección base la pone la configuración. [derivado]
    /// </summary>
    private const string AccountsPath = ContractPrefix + "cuentas";

    /// <summary>
    /// Ruta del alta `A-10` y raíz del listado `A-13`, de la reedición `A-11`, de la eliminación
    /// `A-12` y del detalle `A-14`. Es la misma constante que
    /// `GeometriaFactory.Api.Endpoints.WorkEndpoints.WorksRoute`, sin la barra inicial porque acá
    /// la dirección base la pone la configuración. [derivado]
    /// </summary>
    private const string WorksPath = ContractPrefix + "trabajos";

    /// <summary>
    /// Ruta de la interpretación sin guardar `A-18`. Es la misma constante que
    /// `GeometriaFactory.Api.Endpoints.WorkEndpoints.InterpretationsRoute`, y no cuelga de
    /// `WorksPath` por el mismo motivo que allá: no guarda nada. [derivado]
    /// </summary>
    private const string InterpretationsPath = ContractPrefix + "interpretaciones";

    /// <summary>`GeometriaFactory.Api.Endpoints.ConceptEndpoints.QuestionsRoute`. [derivado]</summary>
    private const string ConceptQuestionsPath = ContractPrefix + "conceptos/consultas";

    /// <summary>La configuración de IA del laboratorio (ADR-14016). Sólo con sesión de administrador.</summary>
    private const string AiConfigurationPath = ContractPrefix + "configuracion-ia";

    /// <summary>Qué funciones de IA ofrece el laboratorio: dos booleanos, sin dirección, modelo ni clave.</summary>
    private const string AiFeaturesPath = ContractPrefix + "ia/funciones";

    /// <summary>
    /// Cuánto espera la Web al servicio de datos en cada pedido (10 s, la ventana de Nielsen).
    /// </summary>
    /// <remarks>
    /// TIENE QUE SER MAYOR QUE EL TOPE DE PISTAS DEL SERVICIO DE DATOS (`AI:TimeoutSeconds`, 8 s por
    /// omisión): así el servicio de datos corta primero y devuelve la plantilla, y la alumna nunca se
    /// queda sin pista por un corte de la Web (REQ-IA-07, G1 de la mesa UX del 2026-11-03). Lo fija
    /// `HintsTimeoutTests.TheDataServiceGivesUpBeforeTheWeb`.
    /// </remarks>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Ruta de las pistas de la capa de IA (expediente 0002). Es la misma constante que
    /// `GeometriaFactory.Api.Endpoints.WorkEndpoints.HintsRoute`. [derivado]
    /// </summary>
    private const string HintsPath = InterpretationsPath + "/pistas";

    /// <summary>
    /// Nombre del parámetro de filtro por alumno de `A-13`. Es la misma constante que
    /// `GeometriaFactory.Api.Endpoints.WorkEndpoints.StudentFilterParameter`, y **va en
    /// castellano porque es superficie y no identificador** (`Norma-De-Nomenclatura.md` §4).
    /// </summary>
    private const string StudentFilterParameter = "alumno";

    /// <summary>
    /// Texto del estado degradado, tomado literal de la maqueta aprobada.
    /// </summary>
    private const string ServiceUnavailableMessage =
        "El laboratorio está en pie, pero no está pudiendo llegar a tus datos en este momento.";

    /// <summary>
    /// Nombre del cliente propio de las pistas (G1 de la mesa UX del 2026-11-03). Lleva la misma
    /// dirección y el mismo reenvío de origen que el cliente común, con su plazo declarado aparte en
    /// <see cref="HintsRequestTimeout"/>.
    /// </summary>
    public const string HintsClientName = "GeometriaFactory.Web.Hints";

    /// <summary>
    /// Plazo del cliente de pistas. Igual que <see cref="RequestTimeout"/>, tiene que quedar por
    /// encima del tope del servicio de datos (`AI:TimeoutSeconds`). Lo fija `HintsTimeoutTests`.
    /// </summary>
    public static readonly TimeSpan HintsRequestTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// El cliente de «Verificar modelo». **No entra en los 10 s**: el modelo más chico medido tarda 13,3 s
    /// en frío, y el servicio corta la precarga a los 120 s (wireframe de configuración de IA, §4.3).
    /// </summary>
    public const string AiModelCheckClientName = "GeometriaFactory.Web.AiModelCheck";

    public static readonly TimeSpan AiModelCheckRequestTimeout = TimeSpan.FromSeconds(130);

    private readonly HttpClient _httpClient;
    private readonly IHttpClientFactory? _httpClientFactory;

    public DataServiceClient(HttpClient httpClient, IHttpClientFactory? httpClientFactory = null)
    {
        _httpClient = httpClient;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>El cliente de pistas si está registrado; si no (pruebas), el común.</summary>
    private HttpClient HintsClient => _httpClientFactory?.CreateClient(HintsClientName) ?? _httpClient;

    /// <summary>El cliente de «Verificar modelo» si está registrado; si no (pruebas), el común.</summary>
    private HttpClient AiModelCheckClient => _httpClientFactory?.CreateClient(AiModelCheckClientName) ?? _httpClient;

    /// <summary>
    /// Consulta el punto de salud del servicio de datos y devuelve lo que el servidor respondió.
    /// </summary>
    /// <remarks>
    /// No traduce ni maquilla la falla: si el servicio está detenido, la excepción sube y la
    /// página de estado la muestra. Es lo que hace demostrable el criterio 2 de la transición
    /// `a` → `b`, que exige recorrer los dos casos —servicio corriendo y servicio detenido—
    /// para probar que el dato es real y no un literal.
    /// </remarks>
    public async Task<ServiceHealth?> GetServiceHealthAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient
            .GetAsync(HealthPath, cancellationToken)
            .ConfigureAwait(false);

        // El punto responde 200 o 503, y el cuerpo es el mismo en los dos casos
        // (`Contratos-REST.md` §3). El 503 no es un error de transporte: es un dato.
        return await response.Content
            .ReadFromJsonAsync<ServiceHealth>(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// `A-17` — Si el laboratorio ya tiene administrador. Devuelve **nulo** cuando el servicio de
    /// datos no pudo responder, y ese nulo significa **«no se sabe»**, nunca «no».
    /// </summary>
    /// <remarks>
    /// LA DISTINCIÓN ENTRE «NO» Y «NO SE SABE» ES LA QUE IMPORTA, y por eso el tipo devuelto es
    /// anulable en lugar de un <c>bool</c> con un valor por omisión. Quien llama es el guardián 1
    /// de `Web ADR-03` §2, y las dos respuestas lo llevan a lugares opuestos: con «no» desvía todo
    /// al aprovisionamiento, y con «no se sabe» **no desvía nada**, porque desviar sobre una
    /// suposición dejaría a la persona en un formulario que el servicio va a rechazar y taparía la
    /// página de estado, que es justamente donde se diagnostica que el servicio no responde.
    ///
    /// NO LLEVA CREDENCIAL, y es lo que hace que sirva: el guardián corre **antes de que nadie se
    /// haya identificado**. Es la segunda consulta anónima del cliente, junto con la de salud.
    ///
    /// LA EXCEPCIÓN DE TRANSPORTE NO SE PROPAGA (RA-03): el mensaje lleva la dirección del
    /// servicio, y acá se convierte en el nulo de «no se sabe» sin texto ninguno.
    /// </remarks>
    public async Task<bool?> GetLaboratoryProvisioningAsync(CancellationToken cancellationToken = default)
    {
        var outcome = await SendAsync<object, LaboratoryProvisioning>(
            HttpMethod.Get, ProvisioningPath, request: null, accessToken: null, cancellationToken)
            .ConfigureAwait(false);

        return outcome.Succeeded ? outcome.Value!.AdministratorConfigured : null;
    }

    /// <summary>`A-03` — Configura la cuenta de administrador del primer arranque.</summary>
    public Task<DataServiceOutcome<AccountSetupResponse>> ConfigureAdministratorAsync(
        AdministratorSetupRequest request,
        CancellationToken cancellationToken = default) =>
        PostAsync<AdministratorSetupRequest, AccountSetupResponse>(
            AdministratorSetupPath, request, accessToken: null, cancellationToken);

    /// <summary>`A-01` — Canjea correo y contraseña por la credencial de sesión.</summary>
    public Task<DataServiceOutcome<SessionResponse>> ExchangeCredentialsAsync(
        CredentialExchangeRequest request,
        CancellationToken cancellationToken = default) =>
        PostAsync<CredentialExchangeRequest, SessionResponse>(
            TokenPath, request, accessToken: null, cancellationToken);

    /// <summary>
    /// `A-05` — Cambia la contraseña propia exigiendo la vigente.
    /// </summary>
    /// <remarks>
    /// La credencial de sesión se adjunta ACÁ, del lado del servidor. Es el único lugar del
    /// producto donde la credencial se usa, y el navegador no participa.
    /// </remarks>
    /// <returns>
    /// Con credencial de sesión, el ACCESO NUEVO que emitió el servicio de datos, que reemplaza al
    /// anterior porque el cambio lo dejó sin efecto (REF-02). Sin credencial —el cambio forzado—,
    /// nulo: la sesión se obtiene después, en el ingreso.
    /// </returns>
    public async Task<DataServiceOutcome<string?>> ChangeOwnPasswordAsync(
        OwnPasswordChangeRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(accessToken))
        {
            var forced = await PostAsync<OwnPasswordChangeRequest, object>(
                OwnPasswordPath, request, accessToken, cancellationToken).ConfigureAwait(false);

            return forced.Succeeded
                ? DataServiceOutcome<string?>.Resolved(null)
                : DataServiceOutcome<string?>.Failed(forced.Error!);
        }

        var renewed = await PostAsync<OwnPasswordChangeRequest, SessionResponse>(
            OwnPasswordPath, request, accessToken, cancellationToken).ConfigureAwait(false);

        return renewed.Succeeded
            ? DataServiceOutcome<string?>.Resolved(renewed.Value!.AccessToken)
            : DataServiceOutcome<string?>.Failed(renewed.Error!);
    }

    /// <summary>`A-02` — Registra la cuenta de un alumno, con tres campos y SIN contraseña.</summary>
    /// <remarks>
    /// NO LLEVA CREDENCIAL, y es el registro de cuenta que `Api CU-03` declara anónimo por
    /// diseño: es la puerta por la que el alumno entra al laboratorio. La cuenta nace `Pending`
    /// y todavía no obtiene acceso (RN-06).
    /// </remarks>
    public Task<DataServiceOutcome<AccountRegistrationResponse>> RegisterAccountAsync(
        AccountRegistrationRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<AccountRegistrationRequest, AccountRegistrationResponse>(
            HttpMethod.Post, AccountsPath, request, accessToken: null, cancellationToken);

    /// <summary>`A-06` — Trae el listado de cuentas de la comisión.</summary>
    /// <remarks>
    /// UN LISTADO VACÍO NO ES UN FALLO: el punto responde `200` con una colección vacía, y quien
    /// llama distingue vacío de fallo por <see cref="DataServiceOutcome{TValue}.Succeeded"/> y no
    /// por el conteo. La credencial se adjunta ACÁ, del lado del servidor.
    /// </remarks>
    public Task<DataServiceOutcome<AccountListItem[]>> ListAccountsAsync(
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, AccountListItem[]>(
            HttpMethod.Get, AccountsPath, request: null, accessToken, cancellationToken);

    /// <summary>`A-07` — Habilita, rehabilita o bloquea una cuenta.</summary>
    /// <remarks>
    /// LA PROVISORIA VIENE EN LA RESPUESTA Y NO SE ESCRIBE ACÁ (RN-14, RN-16). Este método no
    /// tiene ningún parámetro de contraseña y no podría tenerlo: el panel no lleva campo de
    /// contraseña, y el valor lo produce el servicio.
    /// </remarks>
    public Task<DataServiceOutcome<AccountStatusChangeResponse>> ChangeAccountStatusAsync(
        Guid accountId,
        string intendedStatus,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AccountStatusChangeRequest, AccountStatusChangeResponse>(
            HttpMethod.Post,
            $"{AccountsPath}/{accountId}/situacion",
            new AccountStatusChangeRequest(accountId, intendedStatus),
            accessToken,
            cancellationToken);

    /// <summary>`A-08` — Da de baja una cuenta con su confirmación escrita.</summary>
    /// <remarks>
    /// EL CORREO ESCRITO VIAJA EN EL CUERPO Y NO EN LA DIRECCIÓN, que es lo que el contrato
    /// declara: en la ruta o en la cadena de consulta quedaría escrito en el registro de acceso
    /// de cualquier intermediario. La pantalla **no es la última defensa**: el servicio compara y
    /// rechaza con `CONFIRMATION_MISMATCH` cuando no coincide.
    /// </remarks>
    public async Task<DataServiceOutcome<bool>> DeleteAccountAsync(
        Guid accountId,
        string confirmationEmail,
        string? accessToken,
        CancellationToken cancellationToken = default)
    {
        var outcome = await SendAsync<AccountDeletionRequest, object>(
            HttpMethod.Delete,
            $"{AccountsPath}/{accountId}",
            new AccountDeletionRequest(accountId, confirmationEmail),
            accessToken,
            cancellationToken).ConfigureAwait(false);

        return outcome.Succeeded
            ? DataServiceOutcome<bool>.Resolved(true)
            : DataServiceOutcome<bool>.Failed(outcome.Error!);
    }

    /// <summary>`A-09` — Resetea la contraseña de una cuenta de alumno.</summary>
    /// <remarks>
    /// TAMPOCO ACÁ HAY PARÁMETRO DE CONTRASEÑA. La provisoria llega en la respuesta, se muestra
    /// una vez y no se guarda en ninguna parte de esta pieza.
    /// </remarks>
    public Task<DataServiceOutcome<PasswordResetResponse>> ResetAccountPasswordAsync(
        Guid accountId,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<PasswordResetRequest, PasswordResetResponse>(
            HttpMethod.Post,
            $"{AccountsPath}/{accountId}/reseteo-de-contrasena",
            new PasswordResetRequest(accountId),
            accessToken,
            cancellationToken);

    /// <summary>`A-10` — Carga un trabajo con su nombre, su fecha, su descripción y su texto.</summary>
    /// <remarks>
    /// EL TEXTO SE PASA TAL CUAL Y ESTE MÉTODO NO LO MIRA. Ni recorta, ni normaliza saltos de
    /// línea, ni reserializa: la cadena que la superficie recogió del área de texto es la cadena
    /// que viaja (RN-08). Serializar el objeto de solicitud **no** es reserializar el texto: el
    /// texto es un valor de cadena y el serializador lo escribe escapado y lo devuelve idéntico.
    ///
    /// EL ESTADO QUE VUELVE NO SE REINTERPRETA. Que la respuesta traiga `Draft` **no es un
    /// fallo**: la petición se cumplió y el trabajo quedó guardado con su texto. En la etapa `e`
    /// ése es el único resultado posible, porque el texto todavía no se interpreta.
    /// </remarks>
    /// <summary>
    /// `A-18` — Pide la interpretación de un texto **sin guardar nada**.
    /// </summary>
    /// <remarks>
    /// ES LA ÚNICA SALIDA DE ESTA PIEZA QUE NO PERSIGUE UN TRABAJO: no lleva identificador y no
    /// devuelve estado, porque no hay trabajo del que hablar. Lo que trae son las piezas para
    /// dibujar y las observaciones para leer.
    /// </remarks>
    public Task<DataServiceOutcome<WorkInterpretationResponse>> InterpretWorkAsync(
        string originalJson,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<WorkInterpretationRequest, WorkInterpretationResponse>(
            HttpMethod.Post,
            InterpretationsPath,
            new WorkInterpretationRequest(originalJson),
            accessToken,
            cancellationToken);

    /// <summary>
    /// Pide las pistas de las advertencias de un texto **sin guardar nada** (expediente 0002, V1).
    /// </summary>
    /// <remarks>
    /// SÓLO LA LLAMA LA PANTALLA DE ENVÍO, Y SÓLO CON <c>AI:HintsEnabled</c> EN <c>true</c>. Con el
    /// valor por omisión esta pieza no hace ningún pedido nuevo.
    /// </remarks>
    public Task<DataServiceOutcome<WorkHintsResponse>> ExplainObservationsAsync(
        string originalJson,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<WorkHintsRequest, WorkHintsResponse>(
            HintsClient,
            HttpMethod.Post,
            HintsPath,
            new WorkHintsRequest(originalJson),
            accessToken,
            cancellationToken);

    /// <summary>
    /// Pregunta al asistente de conceptos (ADR-14013). SÓLO LA LLAMA <c>ConceptPanel</c>, y sólo con
    /// <c>AI:ConceptsEnabled</c> en <c>true</c>. Usa el cliente de pistas: el mismo plazo, por encima del
    /// corte del servicio (REQ-IA-42).
    /// </summary>
    public Task<DataServiceOutcome<GeometriaFactory.Contracts.Concepts.ConceptAnswerResponse>> AskConceptAsync(
        string question,
        Guid? workId,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<GeometriaFactory.Contracts.Concepts.ConceptQuestionRequest, GeometriaFactory.Contracts.Concepts.ConceptAnswerResponse>(
            HintsClient,
            HttpMethod.Post,
            ConceptQuestionsPath,
            new GeometriaFactory.Contracts.Concepts.ConceptQuestionRequest(question, workId),
            accessToken,
            cancellationToken);

    public Task<DataServiceOutcome<WorkSubmissionResponse>> SubmitWorkAsync(
        WorkSubmissionRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<WorkSubmissionRequest, WorkSubmissionResponse>(
            HttpMethod.Post, WorksPath, request, accessToken, cancellationToken);

    /// <summary>`A-11` — Reedita un trabajo propio que está en `Draft`.</summary>
    /// <remarks>
    /// EL IDENTIFICADOR VIAJA EN LA RUTA, que es la que el punto de acceso usa. El cuerpo lo
    /// vuelve a llevar porque el contrato declara el mismo tipo para el alta y para la reedición,
    /// y quien decide es la ruta: así no hay un lugar donde los dos puedan no coincidir.
    /// </remarks>
    public Task<DataServiceOutcome<WorkSubmissionResponse>> ResubmitWorkAsync(
        Guid workId,
        WorkSubmissionRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<WorkSubmissionRequest, WorkSubmissionResponse>(
            HttpMethod.Post, $"{WorksPath}/{workId}", request, accessToken, cancellationToken);

    /// <summary>`A-12` — Elimina un trabajo.</summary>
    /// <remarks>
    /// NO LLEVA CUERPO, a diferencia de la baja de cuenta: acá no hay confirmación escrita que
    /// transportar. **La pantalla no es la defensa**: quien acota la eliminación al estado
    /// `Draft` para el alumno es el servicio de datos, y lo hace aunque la solicitud no pase por
    /// ninguna pantalla.
    /// </remarks>
    public async Task<DataServiceOutcome<bool>> DeleteWorkAsync(
        Guid workId,
        string? accessToken,
        CancellationToken cancellationToken = default)
    {
        var outcome = await SendAsync<object, object>(
            HttpMethod.Delete, $"{WorksPath}/{workId}", request: null, accessToken, cancellationToken)
            .ConfigureAwait(false);

        return outcome.Succeeded
            ? DataServiceOutcome<bool>.Resolved(true)
            : DataServiceOutcome<bool>.Failed(outcome.Error!);
    }

    /// <summary>`A-15` — Aprueba o rechaza un trabajo en estado `Pendiente`.</summary>
    /// <remarks>
    /// EL COMENTARIO VIAJA SIN VALOR CUANDO NO SE ESCRIBIÓ, y no como cadena vacía: el contrato lo
    /// declara opcional en los dos desenlaces, y una cadena vacía sería un comentario que el alumno
    /// vería como un bloque en blanco.
    ///
    /// **LA PANTALLA NO ES LA DEFENSA**, con el mismo criterio que la eliminación: que la interfaz
    /// sólo ofrezca los botones sobre un trabajo en `Pendiente` no prueba nada. Quien acota el
    /// desenlace al papel de administrador y al estado `Pendiente` es el servicio de datos, y lo
    /// hace aunque la solicitud no pase por ninguna pantalla.
    /// </remarks>
    public Task<DataServiceOutcome<WorkOutcomeResponse>> ResolveWorkAsync(
        Guid workId,
        string outcome,
        string? comment,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<WorkOutcomeRequest, WorkOutcomeResponse>(
            HttpMethod.Post,
            $"{WorksPath}/{workId}/desenlace",
            new WorkOutcomeRequest(workId, outcome, string.IsNullOrWhiteSpace(comment) ? null : comment),
            accessToken,
            cancellationToken);

    /// <summary>`A-13` — Trae el listado de trabajos con el alcance que el papel determina.</summary>
    /// <remarks>
    /// EL ALCANCE NO ES UN PARÁMETRO Y NO SE PODRÍA PEDIR DESDE ACÁ: lo decide el servicio de
    /// datos leyendo el papel del acceso firmado. El alumno recibe los suyos con sus borradores;
    /// el administrador recibe la comisión **menos los borradores**. El único parámetro es el
    /// filtro por alumno, que **acota** lo que ese alcance ya dejó pasar, y para un acceso de
    /// papel `Alumno` el servicio lo ignora.
    ///
    /// UN LISTADO VACÍO NO ES UN FALLO, igual que en `A-06`.
    /// </remarks>
    public Task<DataServiceOutcome<WorkListItem[]>> ListWorksAsync(
        string? accessToken,
        Guid? studentFilter = null,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, WorkListItem[]>(
            HttpMethod.Get,
            studentFilter is { } student
                ? $"{WorksPath}?{StudentFilterParameter}={student.ToString("D", CultureInfo.InvariantCulture)}"
                : WorksPath,
            request: null,
            accessToken,
            cancellationToken);

    /// <summary>`A-14` — Trae el detalle de un trabajo, con su texto original íntegro.</summary>
    /// <remarks>
    /// LOS TRES MOTIVOS DE NEGATIVA SALEN POR LA MISMA PUERTA —el inexistente, el ajeno y el
    /// borrador que el administrador no ve—: mismo código, mismo texto y mismo cuerpo (RN-03).
    /// Quien llama **no puede** distinguirlos, y es deliberado: distinguirlos confirmaría que ese
    /// trabajo existe.
    /// </remarks>
    public Task<DataServiceOutcome<WorkDetailResponse>> GetWorkAsync(
        Guid workId,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, WorkDetailResponse>(
            HttpMethod.Get, $"{WorksPath}/{workId}", request: null, accessToken, cancellationToken);

    /// <summary>
    /// Qué funciones de IA ofrece el laboratorio. Lo leen las pantallas del alumno en cada pedido de página,
    /// en lugar de la configuración propia de esta pieza (ADR-14016: el entorno deja de configurar la IA).
    /// </summary>
    /// <remarks>
    /// ANÓNIMO Y SIN NADA SENSIBLE: dos booleanos. Si el servicio no contesta, quien llama dibuja como si no
    /// se ofreciera ninguna función, que es lo mismo que el laboratorio hace sin modelo.
    /// </remarks>
    public Task<DataServiceOutcome<AiFeaturesView>> GetAiFeaturesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<object, AiFeaturesView>(HttpMethod.Get, AiFeaturesPath, request: null, accessToken: null, cancellationToken);

    /// <summary>La configuración de IA, sin la clave: el servicio nunca la devuelve, ni entera ni en parte.</summary>
    public Task<DataServiceOutcome<AiConfigurationView>> GetAiConfigurationAsync(
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, AiConfigurationView>(HttpMethod.Get, AiConfigurationPath, request: null, accessToken, cancellationToken);

    /// <summary>Guarda cómo se ofrece cada función. Rige desde el pedido siguiente.</summary>
    public Task<DataServiceOutcome<AiConfigurationView>> SaveAiFunctionsAsync(
        AiFunctionsRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AiFunctionsRequest, AiConfigurationView>(HttpMethod.Put, AiConfigurationPath + "/funciones", request, accessToken, cancellationToken);

    /// <summary>
    /// Guarda el servidor de modelos. LA CLAVE VIAJA SÓLO EN ESTE CUERPO, del servidor de esta pieza al
    /// servicio de datos; no vuelve en ninguna respuesta y esta pieza no la guarda.
    /// </summary>
    public Task<DataServiceOutcome<AiConfigurationView>> SaveAiServerAsync(
        AiServerRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AiServerRequest, AiConfigurationView>(HttpMethod.Put, AiConfigurationPath + "/servidor", request, accessToken, cancellationToken);

    /// <summary>Guarda el modelo y sus límites.</summary>
    public Task<DataServiceOutcome<AiConfigurationView>> SaveAiModelAsync(
        AiModelRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AiModelRequest, AiConfigurationView>(HttpMethod.Put, AiConfigurationPath + "/modelo", request, accessToken, cancellationToken);

    /// <summary>Enciende o apaga la IA sin perder la configuración.</summary>
    public Task<DataServiceOutcome<AiConfigurationView>> SwitchAiAsync(
        AiSwitchRequest request,
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AiSwitchRequest, AiConfigurationView>(HttpMethod.Put, AiConfigurationPath + "/interruptor", request, accessToken, cancellationToken);

    /// <summary>Verifica el servidor GUARDADO: pide la lista de modelos y no manda ningún texto.</summary>
    public Task<DataServiceOutcome<AiConnectionCheckResponse>> CheckAiConnectionAsync(
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, AiConnectionCheckResponse>(HttpMethod.Post, AiConfigurationPath + "/verificar-conexion", request: null, accessToken, cancellationToken);

    /// <summary>Verifica el modelo GUARDADO, por su cliente de plazo largo.</summary>
    public Task<DataServiceOutcome<AiModelCheckResponse>> CheckAiModelAsync(
        string? accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, AiModelCheckResponse>(AiModelCheckClient, HttpMethod.Post, AiConfigurationPath + "/verificar-modelo", request: null, accessToken, cancellationToken);

    private Task<DataServiceOutcome<TResponse>> PostAsync<TRequest, TResponse>(
        string path,
        TRequest request,
        string? accessToken,
        CancellationToken cancellationToken) =>
        SendAsync<TRequest, TResponse>(_httpClient, HttpMethod.Post, path, request, accessToken, cancellationToken);

    /// <summary>
    /// El ÚNICO lugar por donde sale una solicitud hacia el servicio de datos, cualquiera sea su
    /// verbo.
    /// </summary>
    /// <remarks>
    /// LOS CUATRO VERBOS PASAN POR ACÁ, y es lo que hace que RA-03 se cumpla sin depender de que
    /// cada método se acuerde: el manejo de la excepción de transporte, la lectura del error del
    /// contrato y el reemplazo del texto que lleva la dirección del servicio están escritos una
    /// sola vez. Un cuerpo nulo no se envía —es el caso del `GET`— y un `DELETE` **sí** lo lleva,
    /// porque el correo escrito como confirmación tiene que viajar en el cuerpo.
    /// </remarks>
    private Task<DataServiceOutcome<TResponse>> SendAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest? request,
        string? accessToken,
        CancellationToken cancellationToken) =>
        SendAsync<TRequest, TResponse>(_httpClient, method, path, request, accessToken, cancellationToken);

    private async Task<DataServiceOutcome<TResponse>> SendAsync<TRequest, TResponse>(
        HttpClient httpClient,
        HttpMethod method,
        string path,
        TRequest? request,
        string? accessToken,
        CancellationToken cancellationToken)
    {
        try
        {
            using var message = new HttpRequestMessage(method, path)
            {
                Content = request is null ? null : JsonContent.Create(request),
            };

            if (!string.IsNullOrEmpty(accessToken))
            {
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            using var response = await httpClient
                .SendAsync(message, cancellationToken)
                .ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                // `A-05` responde `200` sin cuerpo y `A-08` responde `204`: no hay nada que leer
                // y no es un fallo. Los dos se piden con `object` como tipo de respuesta.
                if (typeof(TResponse) == typeof(object))
                {
                    return DataServiceOutcome<TResponse>.Resolved(default!);
                }

                var value = await response.Content
                    .ReadFromJsonAsync<TResponse>(cancellationToken)
                    .ConfigureAwait(false);

                return value is null
                    ? DataServiceOutcome<TResponse>.Failed(Unavailable())
                    : DataServiceOutcome<TResponse>.Resolved(value);
            }

            var error = await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false);
            return DataServiceOutcome<TResponse>.Failed(error);
        }
        catch (HttpRequestException)
        {
            // El mensaje de la excepción lleva la dirección del servicio: no se propaga (RA-03).
            return DataServiceOutcome<TResponse>.Failed(Unavailable());
        }
        catch (TaskCanceledException)
        {
            return DataServiceOutcome<TResponse>.Failed(Unavailable());
        }
    }

    private static async Task<ErrorResponse> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content
                .ReadFromJsonAsync<ErrorResponse>(cancellationToken)
                .ConfigureAwait(false);

            if (error is not null && !string.IsNullOrWhiteSpace(error.Code))
            {
                return error;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException)
        {
            // Una respuesta que no es del contrato no se muestra tal cual: se reemplaza.
        }

        // El `401` de la guardia no lleva código del contrato, y es deliberado (`Api CU-02` §6):
        // acá se lo convierte en el código de credencial inválida, que es lo que la pieza pública
        // necesita para volver a pedir credenciales.
        return response.StatusCode == System.Net.HttpStatusCode.Unauthorized
            ? new ErrorResponse(
                ErrorCode.InvalidCredentials,
                "El correo o la contraseña no corresponden.",
                [],
                DateTimeOffset.UtcNow)
            : Unavailable();
    }

    private static ErrorResponse Unavailable() =>
        new(ErrorCode.ServiceUnavailable, ServiceUnavailableMessage, [], DateTimeOffset.UtcNow);
}
