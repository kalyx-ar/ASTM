# Dependencias

## WDK/SDK Microsoft para COM virtual (#404, 2026-11-01)

Consumidor: build opcional del driver propio `src/PortGate.Server/driver/windows`, UMDF 2.15 para Windows 10 1803+/11 x64. No integra com0com ni SDK/driver tercero. Las herramientas/kit no se redistribuyen con EDC; Windows proporciona el runtime UMDF/reflector. Fuente oficial: [WDK NuGet](https://learn.microsoft.com/en-us/windows-hardware/drivers/install-the-wdk-using-nuget), paquete `Microsoft.Windows.WDK.x64` de nuget.org, autor Microsoft, librerías de plataforma con aprobación implícita EDC y registro previo en [#404](https://github.com/kalyx-ar/EDC/issues/404).

Kit final evaluado: **10.0.26100.6584**, SHA256 del nupkg `C393D03DFB640B5C92F546B32F6770EF68CD3AAF691956E7D66D8E2C28A1B55E`. Dependencia declarada `Microsoft.Windows.SDK.cpp.x64 [10.0.26100,10.0.26101)`; se usa SDK 10.0.26100.0 Microsoft ya instalado. `LICENSE.txt` del paquete rotulado Microsoft pre-release: se utiliza para diseño/build/evaluación, sin desplegar el kit en operación viva. Conservar sus términos en el entorno de herramientas y revisar los aplicables al publicar.

`dotnet nuget verify --all` correcto: firma de autor Microsoft (SHA256 certificado `566A31882BE208BE4422F7CFD66ED09F5D4524A5994F50CCC8B05EC0528C1353`) y repositorio NuGet.org (`1F4B311D9ACC115C8DC8018B5A49E00FCE6DA8E2855F9F014CA6F34570BC482D`), con sello temporal. No se añaden a ninguna lista de confianza EDC. `WdfDriverStubUm.lib` es estática, no un PE Authenticode ni ensamblado Strong Name.

Ensayo inicial: WDK 10.0.28000.2526/SDK 28000, SHA256 `63C939FB5A79295BF40E941DB592681272219B04EDFF095FE2F3D123E5579A90`, mismas firmas válidas y licencia rotulada pre-release. Se conserva como evidencia del primer build, no se mezcla con el kit final. Herramienta InfVerif inicial Authenticode Valid, Microsoft Corporation.

**Driver propio: Authenticode NotSigned; catálogo firmado/instalación pendientes.** El SDK administrado conserva Strong Name de distribución; eso no firma el driver. No se generaron claves/certificados ni se cambiaron test signing, Secure Boot, editores, raíces o baselines. No se declara homologación por compilar o verificar el INF.

Corrección del soft kill switch, 2026-11-01: driver propio 0.2.0.0, mismo WDK/SDK verificado y sin dependencias nuevas. DLL Release SHA256 `8E8D0B0FC087F6C6B2026A16DE19212018A372D5E2883B140FE5484E42A600CC`; InfVerif `/w` correcto e Inf2Cat correcto para 10_RS4/10_CO/10_NI/10_GE x64, sin errores ni advertencias. DLL y catálogo siguen **NotSigned**. La verificación instalada continúa en EDC #408.

Registro de cada dependencia externa: origen, versión, licencia, consumidores, verificación y aprobación.

## Mbed TLS 4.1.1 (PortGate)

| Campo | Valor |
|---|---|
| Uso | Transporte TLS del agente nativo (`src/PortGate.Server/tls`), modo `Tls` de PortGate Link v1 |
| Versión | 4.1.1, rama 4.1 LTS: correcciones de errores y de seguridad hasta al menos marzo de 2029 |
| Mantenedor | Proyecto Mbed TLS bajo TrustedFirmware.org (Linaro), patrocinado por Arm |
| Licencia | Apache-2.0 o GPL-2.0-or-later, a elección; ASTM la usa bajo Apache-2.0 |
| Origen | `https://github.com/Mbed-TLS/mbedtls/releases/download/mbedtls-4.1.1/mbedtls-4.1.1.tar.bz2` |
| Integridad | SHA-256 `3359a349e23db3d5536fcee032ae7b2ecbfc08972fab643089b5cbf2a375c98c`, igual al `mbedtls-4.1.1-sha256sum.txt` y al digest del release; fijado en [CMakeLists.txt de PortGate.Server](https://github.com/kalyx-ar/PortGate/blob/main/src/PortGate.Server/CMakeLists.txt) (`URL_HASH`) |
| Firma | El release no publica firma de código; la verificación es por hash del archivo oficial |
| Incluye | TF-PSA-Crypto (criptografía PSA) y el framework de build del mismo proyecto, dentro del mismo archivo |
| Herramientas de build | CMake; no requiere Python (los archivos generados vienen en el release) |
| Configuración propia | `src/PortGate.Server/tls/config`: `MBEDTLS_THREADING_C` con implementación sobre `std::mutex` y, en el build XP, entropía propia (`RtlGenRandom`) en lugar de `BCryptGenRandom` |
| Distribución | No se copia al repositorio; CMake la descarga y verifica, o usa `-DPORTGATE_MBEDTLS_SOURCE_DIR=<carpeta>` para builds sin red |
| Aprobación | Responsable del proyecto, 24 de octubre de 2026: «usar directamente 4.1 LTS». Se tomó el último parche de la rama (4.1.1, 7 de julio de 2026), que corrige 13 avisos de seguridad de la 4.1.0 |
| Seguimiento | Revisar los avisos de seguridad de cada release 4.1.x y actualizar versión y hash juntos |

ESP32: ESP-IDF trae su propia versión de Mbed TLS. El firmware del agente usará la de ESP-IDF; su versión se registrará cuando exista ese build.

## mlkem-native v2.1.0 (PortGate)

| Campo | Valor |
|---|---|
| Uso | Capa postcuántica ML-KEM-768 (FIPS 203) de Link v1 en el agente nativo (`src/PortGate.Server/pq`); el SDK `PortGate.Client` usa el ML-KEM de la plataforma (.NET) |
| Versión | v2.1.0 |
| Origen | `https://github.com/pq-code-package/mlkem-native` |
| Distribución | Llega con el agente nativo de PortGate (revisión 6e85ff5 o posterior): su commit queda fijado en el CMake de PortGate y ASTM no lo copia ni lo descarga. Se desactiva con `-DPORTGATE_ENABLE_PQ=OFF` y no se compila en el build Windows XP |
| Aprobación y detalle | Registrados en PortGate ([PortGate#3](https://github.com/kalyx-ar/PortGate/issues/3), [PortGate#4](https://github.com/kalyx-ar/PortGate/pull/4)); ASTM sólo cambia de revisión del submódulo |
| Consumidores en ASTM | Agente nativo de `external/PortGate`; `Astm.Transport.PortGate` y `Astm.Service` consumen la capa a través de `PortGate.Client` |

## System.IO.Ports 10.0.13 (Astm.Transport)

| Campo | Valor |
|---|---|
| Uso | COM local de `Astm.Transport` (`LocalSerial`): la biblioteca opcional con la que el anfitrión abre el puerto y entrega el `Stream` a ASTM. El núcleo (`Abstractions`, `Protocol.*`, `Runtime`, `Plugins`) no lo referencia |
| Versión | 10.0.13 (publicada el 13 de octubre de 2026; se descartó 10.0.14, publicada el día anterior al registro) |
| Mantenedor / origen | Microsoft, paquete oficial `System.IO.Ports` de nuget.org; fuente en [dotnet/dotnet](https://github.com/dotnet/dotnet) |
| Licencia | MIT |
| Transitivas | `runtime.native.System.IO.Ports` 10.0.13 y sus paquetes por RID (`linux-*`, `linux-musl-*`, `linux-bionic-*`, `osx-*`, `maccatalyst-*`, `android-*`), todos de Microsoft con la misma versión y licencia: aportan `libSystem.IO.Ports.Native` para Linux y macOS. En Windows no hay biblioteca nativa |
| Integridad | `system.io.ports.10.0.13.nupkg` SHA-256 `d3ffe6417b0e1989fa60650f73be49bc76bba410f7a86f7dd5afd096521e1554` |
| Firma del paquete | `dotnet nuget verify --all`: firma de autor Microsoft Corporation (SHA-256 del certificado `9A1B131B…FEB630`) y de repositorio NuGet.org, ambas válidas |
| Firma de los ensamblados | `lib/net10.0` y `runtimes/win/lib/net10.0/System.IO.Ports.dll`: Authenticode `Valid` (CN=.NET, Microsoft Corporation), Strong Name token `cc7b13ffcd2ddd51`; SHA-256 `da78e722…fe344` y `2be8a41e…e1e36` |
| Pendiente | Verificar los binarios nativos de Linux/macOS cuando exista ese build (P-07) |
| Aprobación | Responsable del proyecto, 26 de octubre de 2026: «Apruebo System.IO.Ports, tener en cuenta que también podría llevarse a Linux o MacOS en un futuro». Desbloquea P-10 |

## Microsoft (.NET, aprobación implícita)

Las bibliotecas de ejecución .NET usan sólo la BCL de .NET 10: `System.Net.Security` (TLS del host), `System.Text.Json`, `System.Threading.Channels` y `System.Text.Encoding.CodePages`.

### Antecedente WPF retirado (2026-10-24; sustituido por MAUI el 2026-10-25)

La GUI solicitada incorpora WPF y `System.Security.Cryptography.ProtectedData` desde **Microsoft.WindowsDesktop.App 10.0.13**, instalado con el SDK oficial 10.0.402 en `C:\Program Files\dotnet`. Es una referencia de framework (`UseWPF`), no un paquete NuGet adicional ni una DLL tomada de terceros. Consumidor: `Astm.Diagnostics.Windows`; `Astm.Diagnostics.Core` y el motor siguen en `net10.0` sin dependencia de Windows. Las referencias entre proyectos son internas a ASTM.

Origen: instalación oficial Microsoft .NET, runtime bajo `shared/Microsoft.WindowsDesktop.App/10.0.13`; código fuente oficial en [dotnet/wpf](https://github.com/dotnet/wpf) y [dotnet/runtime](https://github.com/dotnet/runtime), con licencia MIT del código fuente. La instalación binaria conserva sus términos **MICROSOFT .NET LIBRARY**, `C:\Program Files\dotnet\LICENSE.txt`. El paquete publicado depende del framework instalado: no redistribuye un runtime ni agrega transitivas NuGet de producción. Aprobación implícita de librería oficial dentro de la GUI Windows elegida por el usuario; alcance registrado antes de editar en [EDC#205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6390140976), con esta evidencia de distribución complementaria.

Verificación del runtime local (no sólo las referencias), 2026-10-24:

| Ensamblado (versión CLR 10.0.0.0) | Token Strong Name | SHA-256 | Authenticode |
|---|---|---|---|
| `PresentationFramework.dll` | `31bf3856ad364e35` | `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019` | `Valid` |
| `System.Security.Cryptography.ProtectedData.dll` | `b03f5f7f11d50a3a` | `e8b3b537062fc54282d3ce1379100bde27921a15ad1c53a7f7c92b04ae3abadb` | `Valid` |

No se añade editor/hash a listas de confianza EDC. Los ensamblados propios se verifican con Strong Name de distribución; su Authenticode queda pendiente del release y no se confunde con la firma de Microsoft. No se incorporó ningún paquete de terceros.

## Sólo pruebas

| Paquete | Versión | Licencia | Nota |
|---|---|---|---|
| Microsoft.NET.Test.Sdk | 18.11.0 | MIT | Oficial de Microsoft |
| xunit | 2.9.3 | Apache-2.0 | Misma versión que usa EDC; no se distribuye |
| xunit.runner.visualstudio | 4.0.1 | Apache-2.0 | Misma versión que usa EDC; no se distribuye |

## Diagnostics MAUI y NativeAOT (2026-10-25, EDC#205)

Presentación oficial Microsoft.Maui.Controls 10.0.110, SDK MAUI instalado por Visual Studio, mismo que EDC; licencia MIT. Windows App SDK 1.8.260529003 y transitivas oficiales según el grafo resuelto; System.Security.Cryptography.ProtectedData 10.0.13 preserva DPAPI anterior. Runtime .NET incluido 10.0.13; compilador NativeAOT Microsoft.DotNet.ILCompiler/runtime.win-x64.Microsoft.DotNet.ILCompiler 10.0.13 del SDK oficial (herramienta de compilación, no dependencia distribuida). Licencias de Windows App SDK/SDK nativo y .NET conservadas por la distribución.

Inventario exacto de las 37 dependencias NuGet de MAUI con versión, autor, licencia, repositorio, SHA-256 y SHA-512: [diagnostics-maui-dependencies.json](diagnostics-maui-dependencies.json). Todas verificaron `dotnet nuget verify --all`, salida 0. Origen/nuspec/repositorio oficial y firmas se comprobaron antes de la distribución. Aprobación: solicitud humana expresa de MAUI y aprobación implícita de bibliotecas oficiales dentro de ese alcance; registro previo [EDC#205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6395906842). Sin nuevos paquetes de terceros, Syncfusion o toolkits; consumidores MAUI separados del motor neutral.

**Alerta:** Microsoft.Maui.Controls, Microsoft.Maui, Microsoft.Maui.Graphics y Microsoft.Maui.Controls.Xaml tienen PublicKeyToken nulo. Firma NuGet verificada no equivale a Strong Name de DLL o Authenticode. CS8002 sigue visible exclusivamente como advertencia del EXE MAUI, con alcance registrado [antes del ajuste](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6395998752). Ensamblados propios firmados con token de distribución; ejecutables NativeAOT nativos sin Strong Name CLR. Authenticode propio pendiente del release. No se re-firman bibliotecas oficiales ni se alteran baselines, listas de confianza o derivaciones EDC. Ver [MAUI-Y-NATIVEAOT](MAUI-Y-NATIVEAOT.md).

## Adaptador opcional Kalyx.Globalization.Lang (2026-10-25)

Pedido humano explícito de usar Lang para UI y diagnóstico de plugins. Alcance previo: [EDC#205](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6398309342); inventario precisado antes de compilar en [este comentario](https://github.com/kalyx-ar/EDC/issues/205#issuecomment-6398449976). EnableKalyxLang=true y KalyxGlobalizationProject habilitan la referencia al proyecto propio existente, sin modificarlo. Consumidores: Diagnostics.Core y Diagnostics.Maui. **La publicación estándar conserva seed español y no incluye Lang/SQLite**. La conexión y el proveedor de persistencia pertenecen al anfitrión; no se agrega otro proveedor nativo.

| Dependencia condicional existente | Origen / licencia | Verificación |
|---|---|---|
| Kalyx.Globalization | Código propio del checkout EDC; condiciones de distribución EDC | Strong Name de distribución; fuente local, sin copiar ni alterar su implementación |
| Microsoft.Data.Sqlite.Core 10.0.13 | Microsoft, MIT | Firma NuGet completa correcta; SHA256 661e6696b35e88a5cdceb1ac223dafa303a5af27c7df8bee22156c0ddc5ee0d7 |
| SQLitePCLRaw.core 2.1.13 | Eric Sink/SourceGear, Apache-2.0, [fuente](https://github.com/ericsink/SQLitePCL.raw) | Transitiva de Sqlite.Core ya presente en EDC; firma NuGet completa correcta; SHA256 d93d5f7ab3f864c47722a2d90048c31a1aac743e153d87b9f4a07589ee2f9daf |

Compilación contra Lang existente correcta y prueba con runtime real/conexión DbConnection sintética: traducción de diagnóstico y vocabulario U-WAM, registro de seeds de cada ensamblado y conexión conservada abierta. No acredita persistencia SQLCipher de Diagnostics en EDC ni descarga de traducciones.

**Alerta de firma actualizada:** Microsoft.Maui.Essentials también tiene PublicKeyToken=null; al usar su tipo AppTheme se agrega a las cuatro advertencias directas anteriores. Los cinco CS8002 siguen visibles. Son los paquetes oficiales MAUI 10.0.110 ya verificados, sin nuevos paquetes ni cambios de admisión. Firma NuGet no equivale a Strong Name ni Authenticode; firma Authenticode propia pendiente del release.
