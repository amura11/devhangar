const units: { unit: Intl.RelativeTimeFormatUnit; seconds: number }[] = [
	{ unit: 'year', seconds: 365 * 24 * 60 * 60 },
	{ unit: 'month', seconds: 30 * 24 * 60 * 60 },
	{ unit: 'week', seconds: 7 * 24 * 60 * 60 },
	{ unit: 'day', seconds: 24 * 60 * 60 },
	{ unit: 'hour', seconds: 60 * 60 },
	{ unit: 'minute', seconds: 60 }
];

/** Describes a past moment the way git does, such as "3 hours ago". */
export function formatRelativeTime(date: Date, now: Date, locale?: string): string {
	const elapsedSeconds = Math.round((now.getTime() - date.getTime()) / 1000);
	const format = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' });

	for (const { unit, seconds } of units) {
		if (Math.abs(elapsedSeconds) >= seconds) {
			const count = Math.floor(elapsedSeconds / seconds);

			return format.format(-count, unit);
		}
	}

	return format.format(0, 'second');
}
