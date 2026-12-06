/** Thrown by a provider's connect when the user backed out (e.g. closed Chrome's Cast dialog): not a failure to report */
export class CastCancelledError extends Error {
  constructor() {
    super('Casting was cancelled')
  }
}
