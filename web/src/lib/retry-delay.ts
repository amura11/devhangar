const retryDelays = [0, 1000, 2000, 5000, 10000, 15000];

/** Never gives up: SignalR's default policy stops after about 40 seconds and then leaves the page without live updates until it is reloaded. */
export function nextRetryDelay(retryCount: number): number {
	const index = Math.min(retryCount, retryDelays.length - 1);

	return retryDelays[index];
}
