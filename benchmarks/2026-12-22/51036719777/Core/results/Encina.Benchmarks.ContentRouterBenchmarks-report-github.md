```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 636.5 ns |   9.66 ns |  6.39 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 394.4 ns |  12.48 ns |  8.26 ns |  0.62 |    0.01 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 397.6 ns |   6.18 ns |  4.09 ns |  0.62 |    0.01 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 678.3 ns |   8.18 ns |  4.87 ns |  1.07 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 683.9 ns |  11.81 ns |  7.03 ns |  1.07 |    0.01 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 194.6 ns |   3.58 ns |  2.37 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 354.3 ns |  14.49 ns |  9.59 ns |  0.56 |    0.02 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 653.3 ns | 283.10 ns | 15.52 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 405.9 ns |  19.19 ns |  1.05 ns |  0.62 |    0.01 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 407.7 ns |  29.20 ns |  1.60 ns |  0.62 |    0.01 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 684.1 ns |  66.01 ns |  3.62 ns |  1.05 |    0.02 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 712.3 ns |  23.68 ns |  1.30 ns |  1.09 |    0.02 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 191.2 ns |  39.55 ns |  2.17 ns |  0.29 |    0.01 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 330.9 ns |  69.83 ns |  3.83 ns |  0.51 |    0.01 | 0.0763 |    1280 B |        1.42 |
