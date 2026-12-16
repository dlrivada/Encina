```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean          | Error        | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |--------------:|-------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |  10,049.88 ns |   439.834 ns | 290.923 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     |  12,865.91 ns |   241.547 ns | 159.768 ns | 1.281 |    0.04 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     |  99,047.32 ns | 1,355.028 ns | 896.267 ns | 9.863 |    0.30 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |     132.83 ns |     3.130 ns |   2.070 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |     223.51 ns |     0.735 ns |   0.437 ns | 0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |      23.38 ns |     1.307 ns |   0.865 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |      24.94 ns |     1.913 ns |   1.265 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |     288.66 ns |     1.391 ns |   0.920 ns | 0.029 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |     221.97 ns |     3.828 ns |   2.532 ns | 0.022 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
|                                   |            |                |             |               |              |            |       |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  10,293.94 ns | 1,169.804 ns |  64.121 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           |  13,139.67 ns |   189.855 ns |  10.407 ns | 1.276 |    0.01 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 100,032.37 ns | 6,532.269 ns | 358.056 ns | 9.718 |    0.06 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |     135.30 ns |     5.257 ns |   0.288 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |     220.42 ns |     9.190 ns |   0.504 ns | 0.021 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |      24.05 ns |     4.306 ns |   0.236 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |      25.47 ns |     1.358 ns |   0.074 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |     290.27 ns |     9.683 ns |   0.531 ns | 0.028 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |     218.61 ns |    84.318 ns |   4.622 ns | 0.021 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
