// https://docs.expo.dev/guides/using-eslint/
// For more info, see https://github.com/storybookjs/eslint-plugin-storybook#configuration-flat-config-format
const storybook = require('eslint-plugin-storybook');
const { defineConfig } = require('eslint/config');
const expoConfig = require('eslint-config-expo/flat');

module.exports = defineConfig([
  expoConfig,
  {
    ignores: ['dist/*'],
  },
  {
    rules: {
      // Every if gets braces, even a one-line early return
      curly: ['error', 'all'],
    },
  },
  ...storybook.configs['flat/recommended'],
]);
