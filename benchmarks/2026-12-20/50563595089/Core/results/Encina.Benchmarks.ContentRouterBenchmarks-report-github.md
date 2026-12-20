```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 3           | 735.9 ns |  2.38 ns |  1.25 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 3           | 499.0 ns |  2.34 ns |  1.23 ns |  0.68 |    0.00 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 3           | 494.5 ns |  1.83 ns |  1.21 ns |  0.67 |    0.00 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 3           | 781.4 ns |  4.12 ns |  2.15 ns |  1.06 |    0.00 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 3           | 789.6 ns |  5.46 ns |  3.25 ns |  1.07 |    0.00 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 3           | 264.4 ns |  5.72 ns |  3.79 ns |  0.36 |    0.00 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 3           | 481.5 ns | 19.03 ns | 12.58 ns |  0.65 |    0.02 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |             |          |          |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | MediumRun  | 15             | 2           | 10          | 752.5 ns |  3.50 ns |  5.24 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | MediumRun  | 15             | 2           | 10          | 498.5 ns |  2.07 ns |  3.10 ns |  0.66 |    0.01 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | MediumRun  | 15             | 2           | 10          | 494.4 ns |  1.24 ns |  1.86 ns |  0.66 |    0.01 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | MediumRun  | 15             | 2           | 10          | 782.6 ns |  3.88 ns |  5.80 ns |  1.04 |    0.01 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | MediumRun  | 15             | 2           | 10          | 780.6 ns |  4.71 ns |  6.91 ns |  1.04 |    0.01 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | MediumRun  | 15             | 2           | 10          | 269.0 ns |  4.28 ns |  6.41 ns |  0.36 |    0.01 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | MediumRun  | 15             | 2           | 10          | 468.9 ns |  6.15 ns |  8.81 ns |  0.62 |    0.01 | 0.0153 |    1280 B |        1.42 |
