import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { formatRelativeTime } from './relative-time.ts';

const now = new Date('2026-12-20T12:00:00Z');

function secondsBefore(seconds: number): Date {
	return new Date(now.getTime() - seconds * 1000);
}

describe('formatRelativeTime', () => {
	it('says now for the last few seconds', () => {
		assert.equal(formatRelativeTime(secondsBefore(20), now, 'en'), 'now');
	});

	it('rounds down to the largest whole unit', () => {
		assert.equal(formatRelativeTime(secondsBefore(5 * 60 + 59), now, 'en'), '5 minutes ago');
		assert.equal(formatRelativeTime(secondsBefore(3 * 60 * 60), now, 'en'), '3 hours ago');
	});

	it('uses words for one unit back', () => {
		assert.equal(formatRelativeTime(secondsBefore(26 * 60 * 60), now, 'en'), 'yesterday');
	});

	it('reaches weeks, months and years', () => {
		assert.equal(formatRelativeTime(secondsBefore(15 * 24 * 60 * 60), now, 'en'), '2 weeks ago');
		assert.equal(formatRelativeTime(secondsBefore(400 * 24 * 60 * 60), now, 'en'), 'last year');
	});
});
