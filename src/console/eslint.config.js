import js from '@eslint/js'
import ts from 'typescript-eslint'

export default [
  { ignores: ['**/*.d.ts'] },
  js.configs.recommended,
  ...ts.configs.recommended,
]
