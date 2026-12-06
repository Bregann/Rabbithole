import { Bonjour, Browser, Service, ServiceConfig } from 'bonjour-service'
import { ChromecastDevice } from '../../shared/bridgeTypes'
import { localIPv4Addresses } from '../network/networkInterfaces'
import { isPrivateIPv4 } from '../network/privateAddress'

const REQUERY_EVERY_MS = 8000
/** Capabilities bit for a screen (the TXT record's ca) */
const VIDEO_OUT = 1

const toDevice = (service: Service): ChromecastDevice | null => {
  const txt = (service.txt ?? {}) as Record<string, string>
  const referer = service.referer?.address ?? ''
  const host = (service.addresses ?? []).find(isPrivateIPv4) ?? (isPrivateIPv4(referer) ? referer : null)

  if (host === null || txt.id === undefined) {
    return null
  }

  return {
    id: txt.id,
    name: txt.fn || service.name,
    model: txt.md || null,
    host,
    port: service.port,
    hasScreen: (Number(txt.ca) & VIDEO_OUT) !== 0,
  }
}

/**
 * Finds Chromecasts (and Cast speaker groups) with mDNS while running, asking from every home network interface
 * (as with SSDP, Windows would otherwise ask on one, often a virtual one). Reports the whole list on every change,
 * and asks again every few seconds, as devices only announce themselves now and then
 */
export function startChromecastDiscovery(onDevices: (_devices: ChromecastDevice[]) => void): () => void {
  const searches: { bonjour: Bonjour, browser: Browser }[] = []

  const report = () => {
    const devices = searches
      .flatMap(({ browser }) => browser.services)
      .map(toDevice)
      .filter((device): device is ChromecastDevice => device !== null)

    onDevices([...new Map(devices.map((device) => [device.id, device])).values()])
  }

  for (const address of localIPv4Addresses()) {
    // The options go on to multicast-dns, which takes the interface; bonjour-service's types leave it out.
    // An interface that can't do multicast just finds nothing
    const bonjour = new Bonjour({ interface: address } as Partial<ServiceConfig>, () => {})
    const browser = bonjour.find({ type: 'googlecast' })
    browser.on('up', report)
    browser.on('down', report)
    searches.push({ bonjour, browser })
  }

  const timer = setInterval(() => searches.forEach(({ browser }) => browser.update()), REQUERY_EVERY_MS)

  return () => {
    clearInterval(timer)
    searches.forEach(({ bonjour, browser }) => {
      browser.stop()
      bonjour.destroy()
    })
  }
}
