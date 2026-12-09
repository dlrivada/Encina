```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.44 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 10,012.98 ns |   196.904 ns | 130.240 ns |  1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 12,952.64 ns |   108.859 ns |  72.004 ns |  1.294 |    0.02 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 99,753.60 ns |   275.437 ns | 182.185 ns |  9.964 |    0.12 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |    135.13 ns |     0.433 ns |   0.287 ns |  0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |    221.05 ns |     1.656 ns |   1.095 ns |  0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |     23.09 ns |     0.554 ns |   0.367 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |     22.73 ns |     0.328 ns |   0.195 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |    289.82 ns |     1.148 ns |   0.759 ns |  0.029 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |    208.84 ns |     1.953 ns |   1.292 ns |  0.021 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
|                                   |            |                |             |              |              |            |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  9,816.72 ns | 1,154.505 ns |  63.282 ns |  1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           | 12,597.76 ns | 1,131.894 ns |  62.043 ns |  1.283 |    0.01 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 98,197.76 ns | 4,030.215 ns | 220.910 ns | 10.003 |    0.06 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |    130.56 ns |     7.985 ns |   0.438 ns |  0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |    217.60 ns |    22.447 ns |   1.230 ns |  0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |     23.02 ns |     5.305 ns |   0.291 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |     22.75 ns |     5.015 ns |   0.275 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |    286.48 ns |    10.548 ns |   0.578 ns |  0.029 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |    211.92 ns |    53.884 ns |   2.954 ns |  0.022 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
