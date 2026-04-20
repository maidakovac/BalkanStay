declare global {
  var appLog: (...args: unknown[]) => void;
  var appWarn: (...args: unknown[]) => void;
  var appError: (...args: unknown[]) => void;
}

export {};
