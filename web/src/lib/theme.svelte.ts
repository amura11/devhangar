export type ColorMode = 'light' | 'dark' | 'system';

export interface ThemeOption {
	id: string;
	name: string;
}

export const themes: ThemeOption[] = [
	{ id: 'terminus', name: 'Terminus' },
	{ id: 'cerberus', name: 'Cerberus' },
	{ id: 'catppuccin', name: 'Catppuccin' },
	{ id: 'modern', name: 'Modern' },
	{ id: 'rose', name: 'Rose' },
	{ id: 'mint', name: 'Mint' }
];

const themeKey = 'devhangar.theme';
const modeKey = 'devhangar.mode';
const defaultTheme = 'terminus';

class ThemeState {
	theme = $state(defaultTheme);
	mode = $state<ColorMode>('system');

	/** Reads the saved choices and starts following the operating system's preference. Call once, in the browser. */
	init() {
		const savedTheme = localStorage.getItem(themeKey);
		const savedMode = localStorage.getItem(modeKey);

		this.theme = themes.some((t) => t.id === savedTheme) ? (savedTheme as string) : defaultTheme;
		this.mode = savedMode === 'light' || savedMode === 'dark' ? savedMode : 'system';
		this.apply();

		const query = matchMedia('(prefers-color-scheme: dark)');
		const onChange = () => this.apply();
		query.addEventListener('change', onChange);

		return () => query.removeEventListener('change', onChange);
	}

	setTheme(id: string) {
		this.theme = id;
		localStorage.setItem(themeKey, id);
		this.apply();
	}

	setMode(mode: ColorMode) {
		this.mode = mode;
		localStorage.setItem(modeKey, mode);
		this.apply();
	}

	private apply() {
		const prefersDark = matchMedia('(prefers-color-scheme: dark)').matches;
		const dark = this.mode === 'dark' || (this.mode === 'system' && prefersDark);
		const root = document.documentElement;

		root.setAttribute('data-theme', this.theme);
		root.setAttribute('data-mode', dark ? 'dark' : 'light');
	}
}

export const themeState = new ThemeState();
