```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 3           | 672.3 ns |  8.97 ns |  5.94 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 3           | 404.1 ns |  3.98 ns |  2.37 ns |  0.60 |    0.01 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 3           | 408.9 ns |  5.04 ns |  3.33 ns |  0.61 |    0.01 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 3           | 708.1 ns | 10.87 ns |  7.19 ns |  1.05 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 3           | 734.7 ns | 17.13 ns | 11.33 ns |  1.09 |    0.02 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 3           | 204.6 ns |  2.13 ns |  1.27 ns |  0.30 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 3           | 368.6 ns | 20.17 ns | 13.34 ns |  0.55 |    0.02 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |             |          |          |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | MediumRun  | 15             | 2           | 10          | 676.8 ns |  7.96 ns | 11.66 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | MediumRun  | 15             | 2           | 10          | 407.5 ns |  3.88 ns |  5.56 ns |  0.60 |    0.01 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | MediumRun  | 15             | 2           | 10          | 409.9 ns |  3.13 ns |  4.39 ns |  0.61 |    0.01 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | MediumRun  | 15             | 2           | 10          | 718.2 ns |  4.48 ns |  6.28 ns |  1.06 |    0.02 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | MediumRun  | 15             | 2           | 10          | 719.1 ns | 13.53 ns | 19.40 ns |  1.06 |    0.03 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | MediumRun  | 15             | 2           | 10          | 209.1 ns |  2.12 ns |  3.11 ns |  0.31 |    0.01 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | MediumRun  | 15             | 2           | 10          | 385.1 ns |  5.79 ns |  8.67 ns |  0.57 |    0.02 | 0.0763 |    1280 B |        1.42 |
