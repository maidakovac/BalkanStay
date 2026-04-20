import { environment } from '../../environments/environment';

type LogArgs = unknown[];
type LoggerFn = (...args: LogArgs) => void;

const noop: LoggerFn = () => undefined;

const bindConsole = (method: 'log' | 'warn' | 'error'): LoggerFn =>
  console[method].bind(console) as LoggerFn;

const appLogImpl = environment.logging.enableDebug ? bindConsole('log') : noop;
const appWarnImpl = environment.logging.enableDebug ? bindConsole('warn') : noop;
const appErrorImpl = environment.logging.enableError ? bindConsole('error') : noop;

globalThis.appLog = (...args: LogArgs) => appLogImpl(...args);
globalThis.appWarn = (...args: LogArgs) => appWarnImpl(...args);
globalThis.appError = (...args: LogArgs) => appErrorImpl(...args);

export {};
