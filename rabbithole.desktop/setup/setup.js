const form = document.getElementById('form')
const input = document.getElementById('serverUrl')
const error = document.getElementById('error')
const save = document.getElementById('save')

window.rabbitholeSetup.getServerUrl().then(({ serverUrl }) => {
  input.value = serverUrl
  input.select()
})

form.addEventListener('submit', async (event) => {
  event.preventDefault()
  error.textContent = ''
  save.disabled = true
  save.textContent = 'Connecting…'

  const problem = await window.rabbitholeSetup.saveServerUrl(input.value)

  if (problem !== null) {
    error.textContent = problem
    save.disabled = false
    save.textContent = 'Connect'
  }
})
