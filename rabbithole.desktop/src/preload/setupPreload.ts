import { contextBridge, ipcRenderer } from 'electron'

/** For the first-run page (setup/setup.html) only: read and save the server's address */
contextBridge.exposeInMainWorld('rabbitholeSetup', {
  getServerUrl: (): Promise<{ serverUrl: string }> => ipcRenderer.invoke('setup:get'),
  saveServerUrl: (serverUrl: string): Promise<string | null> => ipcRenderer.invoke('setup:save', serverUrl),
})
