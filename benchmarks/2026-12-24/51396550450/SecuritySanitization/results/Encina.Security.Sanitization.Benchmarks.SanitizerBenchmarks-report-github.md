```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean          | Error         | StdDev       | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |--------------:|--------------:|-------------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |   9,976.34 ns |    950.573 ns |   628.745 ns |  1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     |  12,218.67 ns |    160.961 ns |   106.466 ns |  1.229 |    0.07 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 102,252.12 ns | 10,214.733 ns | 6,756.413 ns | 10.285 |    0.88 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |     127.09 ns |      0.651 ns |     0.388 ns |  0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |     209.96 ns |      1.210 ns |     0.720 ns |  0.021 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |      24.21 ns |      1.851 ns |     1.224 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |      23.86 ns |      0.264 ns |     0.138 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |     272.00 ns |      1.027 ns |     0.679 ns |  0.027 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |     220.58 ns |     17.099 ns |    11.310 ns |  0.022 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
|                                   |            |                |             |               |               |              |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |   9,904.64 ns |    819.838 ns |    44.938 ns |  1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           |  12,945.77 ns |  9,888.966 ns |   542.048 ns |  1.307 |    0.05 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           |  96,437.48 ns |  3,053.009 ns |   167.346 ns |  9.737 |    0.04 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |     128.45 ns |     20.976 ns |     1.150 ns |  0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |     230.79 ns |    320.781 ns |    17.583 ns |  0.023 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |      23.42 ns |      1.873 ns |     0.103 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |      24.07 ns |      6.435 ns |     0.353 ns |  0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |     308.16 ns |    298.454 ns |    16.359 ns |  0.031 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |     217.67 ns |    103.507 ns |     5.674 ns |  0.022 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
