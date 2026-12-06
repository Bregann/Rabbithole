import { XMLParser } from 'fast-xml-parser'

/**
 * Parses UPnP XML (device descriptions, SOAP replies, Sonos topology). Namespace prefixes are dropped, values stay
 * strings, attributes are prefixed with @_, and the elements that can repeat are always arrays.
 */
const parser = new XMLParser({
  ignoreAttributes: false,
  attributeNamePrefix: '@_',
  removeNSPrefix: true,
  parseTagValue: false,
  parseAttributeValue: false,
  trimValues: true,
  isArray: (name) => ['device', 'service', 'ZoneGroup', 'ZoneGroupMember'].includes(name),
})

// fast-xml-parser's output is untyped by nature; callers read it through small typed helpers
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export type XmlNode = any

export const parseXml = (xml: string): XmlNode => parser.parse(xml)

export const escapeXml = (value: string): string =>
  value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&apos;')

/** A node's text, whether the parser gave a plain string or an object with attributes */
export const textOf = (node: XmlNode): string => {
  if (node === undefined || node === null) {
    return ''
  }

  return typeof node === 'object' ? String(node['#text'] ?? '') : String(node)
}
