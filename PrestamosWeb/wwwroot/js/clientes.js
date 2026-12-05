
function formatearTelefono(valor) {
  const digitos = valor.replace(/\D/g, '');
  if (digitos.length !== 10) return valor;
  return digitos.slice(0, 3) + '-' + digitos.slice(3, 6) + '-' + digitos.slice(6);
}

document.addEventListener('blur', function (e) {
  if (e.target.classList && e.target.classList.contains('input-telefono')) {
    e.target.value = formatearTelefono(e.target.value);
  }
}, true);

function soloLetras(valor) {
    return valor.replace(/[^A-Za-zÁÉÍÓÚáéíóúÑñ ]/g, '');
}
function soloNumeros(valor) {
    return valor.replace(/[^0-9\-]/g, '');
}
document.addEventListener('input', function (e) {
    if (e.target.classList && e.target.classList.contains('input-solo-letras')) {
        e.target.value = soloLetras(e.target.value);
    }
    if (e.target.classList && e.target.classList.contains('input-solo-numeros')) {
        e.target.value = soloNumeros(e.target.value);
    }
}, true);

function agregarTelefono() {
  const contenedor = document.getElementById('filas-telefonos');
  const indice = contenedor.querySelectorAll('.fila-dinamica').length;
  const fila = document.createElement('div');
  fila.className = 'fila-dinamica';
  fila.innerHTML = `
    <select name="telefono_tipo">
      <option value="Celular">Celular</option>
      <option value="Casa">Casa</option>
      <option value="Trabajo">Trabajo</option>
    </select>
    <input type="text" name="telefono_numero" class="input-telefono" placeholder="809-000-0000">
    <label class="radio-principal"><input type="radio" name="telefono_principal" value="${indice}"> Principal</label>
    <button type="button" class="btn btn-quitar" onclick="quitarFila(this)">✕</button>
  `;
  contenedor.appendChild(fila);
}

function agregarFamiliar() {
  const contenedor = document.getElementById('filas-familiares');
  const fila = document.createElement('div');
  fila.className = 'fila-dinamica fila-familiar';
  fila.innerHTML = `
    <select name="familiar_tipo">
      <option value="Cercano">Cercano</option>
      <option value="NoConvive">No convive</option>
    </select>
    <input type="text" name="familiar_nombre" placeholder="Nombre">
    <input type="text" name="familiar_parentesco" placeholder="Parentesco">
    <input type="text" name="familiar_telefono" class="input-telefono" placeholder="Teléfono">
    <input type="text" name="familiar_direccion" placeholder="Dirección">
    <button type="button" class="btn btn-quitar" onclick="quitarFila(this)">✕</button>
  `;
  contenedor.appendChild(fila);
}

function agregarReferencia() {
  const contenedor = document.getElementById('filas-referencias');
  const actuales = contenedor.querySelectorAll('.fila-dinamica').length;
  if (actuales >= 3) {
    alert('Máximo 3 referencias.');
    return;
  }
  const fila = document.createElement('div');
  fila.className = 'fila-dinamica';
  fila.innerHTML = `
    <input type="text" name="referencia_nombre" placeholder="Nombre">
    <input type="text" name="referencia_telefono" class="input-telefono" placeholder="Teléfono">
    <button type="button" class="btn btn-quitar" onclick="quitarFila(this)">✕</button>
  `;
  contenedor.appendChild(fila);
}

function quitarFila(boton) {
  boton.parentElement.remove();
}

async function buscarGarante() {
  const documento = document.getElementById('garante_numero_documento').value.trim();
  const mensaje = document.getElementById('garante_mensaje');
  const miDocumento = document.querySelector('input[name="numero_documento"]').value.trim();

  if (!documento) {
    mensaje.textContent = '';
    return;
  }
  if (documento === miDocumento) {
    mensaje.textContent = 'El garante no puede ser el mismo cliente.';
    document.getElementById('garante_nombres').value = '';
    document.getElementById('garante_apellidos').value = '';
    return;
  }

  const respuesta = await fetch('/Clientes/ApiBuscarGarante/' + encodeURIComponent(documento));
  const datos = await respuesta.json();

  if (datos.encontrado) {
    document.getElementById('garante_tipo_documento_id').value = datos.cliente.tipo_documento_id;
    document.getElementById('garante_nacionalidad_id').value = datos.cliente.nacionalidad_id;
    document.getElementById('garante_nombres').value = datos.cliente.nombres;
    document.getElementById('garante_apellidos').value = datos.cliente.apellidos;
    document.getElementById('garante_direccion').value = datos.cliente.direccion || '';
    document.getElementById('garante_telefono').value = datos.cliente.telefono || '';
    mensaje.textContent = 'Persona ya registrada: se cargaron sus datos automáticamente.';
  } else {
    mensaje.textContent = 'No existe todavía: completa sus datos manualmente y se guardará como nuevo registro.';
  }
}
