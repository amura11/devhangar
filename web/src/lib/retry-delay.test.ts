import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { nextRetryDelay } from './retry-delay.ts';

describe('nextRetryDelay', () => {
	it('retries at once the first time', () => {
		assert.equal(nextRetryDelay(0), 0);
	});

	it('backs off as attempts fail', () => {
		assert.equal(nextRetryDelay(1), 1000);
		assert.equal(nextRetryDelay(3), 5000);
	});

	it('keeps retrying at the longest delay instead of giving up', () => {
		assert.equal(nextRetryDelay(5), 15000);
		assert.equal(nextRetryDelay(500), 15000);
	});
});
