```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |--------------:|-------------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |  10,719.57 ns |   161.289 ns | 106.682 ns |  1.000 |    0.00 | 0.8545 | 0.0153 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     |  14,098.29 ns |   247.131 ns | 163.462 ns |  1.315 |    0.02 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 113,656.27 ns | 1,206.185 ns | 797.817 ns | 10.604 |    0.12 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |     147.96 ns |     1.591 ns |   1.053 ns |  0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |     233.63 ns |     1.047 ns |   0.693 ns |  0.022 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |      23.76 ns |     0.529 ns |   0.350 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |      22.17 ns |     0.450 ns |   0.298 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |     301.80 ns |     2.282 ns |   1.509 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |     196.79 ns |     3.886 ns |   2.312 ns |  0.018 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |               |              |            |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  10,245.65 ns |   914.600 ns |  50.132 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           |  13,619.29 ns |   661.348 ns |  36.251 ns |  1.329 |    0.01 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 111,783.98 ns | 4,514.627 ns | 247.462 ns | 10.911 |    0.05 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |     146.13 ns |     3.614 ns |   0.198 ns |  0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |     233.51 ns |    19.613 ns |   1.075 ns |  0.023 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |      23.46 ns |    22.188 ns |   1.216 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |      21.82 ns |     1.753 ns |   0.096 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |     297.63 ns |    54.075 ns |   2.964 ns |  0.029 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |     193.71 ns |    32.586 ns |   1.786 ns |  0.019 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
