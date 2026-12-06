/**
 * Sends a renderer's commands one at a time, in order: a seek has to arrive after the load it belongs to, and
 * renderers handle overlapping requests badly. A failed command is reported and the queue carries on
 */
export function createCommandQueue(onError: (_error: unknown) => void) {
  let chain: Promise<void> = Promise.resolve()

  return {
    run: (command: () => Promise<void>) => {
      chain = chain.then(command).catch(onError)
    },
    /** Resolves once everything queued so far has been sent */
    idle: () => chain,
  }
}
