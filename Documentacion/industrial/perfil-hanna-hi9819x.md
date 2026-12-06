# Hanna HI98190 y HI98191 · pH por USB

El perfil `hanna.hi98190-hi98191.usb-ras` toma el flujo de la interfaz USB que el fabricante habilita para uso con un terminal, con 8N1 y sin control de flujo. `HannaPhMeter.ReadAsync` solicita la lectura actual con `RAS` y procesa los modos de pH 00, 01 y 02. Conserva el pH, los mV del electrodo y la temperatura en °C con sus campos originales, resolución y estados de rango. También informa si hay sonda de temperatura y si el instrumento marca fuera del alcance de calibración. [Manual MAN98191, PC Interface](https://www.hannainst.com/hubfs/product-manuals/MAN98191_05_19.pdf#page=49)

El lector comprueba el encuadre STX/ETX y valida el byte bajo de la suma en dos caracteres hexadecimales. Los valores marcados por el instrumento como fuera de rango conservan su texto de origen y se devuelven sin valor numérico. Los errores de respuesta se reflejan en el recibo.

Las pruebas usan tramas sintéticas basadas en los campos del manual. En el piloto queda cotejar el puerto que presenta el controlador USB, confirmar la representación del checksum en una captura y contrastar la lectura y los estados de rango con la pantalla. [Seguimiento #34](https://github.com/kalyx-ar/ASTM/issues/34)
