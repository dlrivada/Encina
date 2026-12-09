```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |--------------:|-------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |  13,190.12 ns |    32.812 ns |  17.161 ns |  1.000 |    0.00 | 0.1678 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     |  17,152.33 ns |   207.005 ns | 123.185 ns |  1.300 |    0.01 | 0.1526 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 133,434.01 ns | 1,044.456 ns | 621.539 ns | 10.116 |    0.05 | 0.7324 |   76590 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |     176.18 ns |     0.824 ns |   0.545 ns |  0.013 |    0.00 | 0.0021 |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |     291.55 ns |     1.402 ns |   0.835 ns |  0.022 |    0.00 | 0.0029 |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |      32.20 ns |     0.228 ns |   0.136 ns |  0.002 |    0.00 | 0.0005 |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |      32.55 ns |     0.268 ns |   0.159 ns |  0.002 |    0.00 | 0.0005 |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |     396.60 ns |     4.475 ns |   2.960 ns |  0.030 |    0.00 | 0.0024 |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |     301.12 ns |     0.927 ns |   0.613 ns |  0.023 |    0.00 | 0.0076 |     648 B |       0.045 |
|                                   |            |                |             |               |              |            |        |         |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  13,367.52 ns |   375.897 ns |  20.604 ns |  1.000 |    0.00 | 0.1678 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           |  17,199.25 ns | 2,307.437 ns | 126.478 ns |  1.287 |    0.01 | 0.1526 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 131,554.04 ns | 6,368.050 ns | 349.054 ns |  9.841 |    0.03 | 0.7324 |   76590 B |       5.325 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |     178.98 ns |    50.329 ns |   2.759 ns |  0.013 |    0.00 | 0.0021 |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |     288.55 ns |    24.044 ns |   1.318 ns |  0.022 |    0.00 | 0.0029 |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |      31.41 ns |     0.995 ns |   0.055 ns |  0.002 |    0.00 | 0.0005 |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |      32.19 ns |     1.131 ns |   0.062 ns |  0.002 |    0.00 | 0.0005 |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |     389.29 ns |    19.259 ns |   1.056 ns |  0.029 |    0.00 | 0.0024 |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |     292.25 ns |    11.935 ns |   0.654 ns |  0.022 |    0.00 | 0.0076 |     648 B |       0.045 |
