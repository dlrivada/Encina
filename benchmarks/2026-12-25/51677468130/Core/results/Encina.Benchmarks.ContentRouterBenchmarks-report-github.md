```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error   | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |---------:|--------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 3           | 808.3 ns | 9.44 ns | 6.24 ns |  1.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 3           | 552.2 ns | 3.04 ns | 2.01 ns |  0.68 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 3           | 560.8 ns | 1.12 ns | 0.67 ns |  0.69 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 3           | 858.3 ns | 2.11 ns | 1.25 ns |  1.06 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 3           | 847.5 ns | 5.24 ns | 3.12 ns |  1.05 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 3           | 268.8 ns | 3.12 ns | 1.86 ns |  0.33 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 3           | 485.1 ns | 8.08 ns | 5.34 ns |  0.60 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |             |          |         |         |       |        |           |             |
| SimpleRoute_SingleCondition  | MediumRun  | 15             | 2           | 10          | 814.4 ns | 2.35 ns | 3.36 ns |  1.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | MediumRun  | 15             | 2           | 10          | 548.8 ns | 1.27 ns | 1.86 ns |  0.67 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | MediumRun  | 15             | 2           | 10          | 541.2 ns | 2.02 ns | 2.90 ns |  0.66 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | MediumRun  | 15             | 2           | 10          | 849.8 ns | 3.64 ns | 5.45 ns |  1.04 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | MediumRun  | 15             | 2           | 10          | 860.7 ns | 6.44 ns | 9.23 ns |  1.06 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | MediumRun  | 15             | 2           | 10          | 273.0 ns | 0.93 ns | 1.36 ns |  0.34 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | MediumRun  | 15             | 2           | 10          | 496.5 ns | 2.78 ns | 4.17 ns |  0.61 | 0.0153 |    1280 B |        1.23 |
