```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 842.6 ns |   5.89 ns |  3.50 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 516.3 ns |   7.48 ns |  4.95 ns |  0.61 |    0.01 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 515.4 ns |   3.72 ns |  2.21 ns |  0.61 |    0.00 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 925.9 ns |   6.00 ns |  3.57 ns |  1.10 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 918.4 ns |   7.56 ns |  5.00 ns |  1.09 |    0.01 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 283.7 ns |   1.16 ns |  0.69 ns |  0.34 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 512.0 ns |   4.48 ns |  2.97 ns |  0.61 |    0.00 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 855.9 ns | 191.27 ns | 10.48 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 522.7 ns |  42.63 ns |  2.34 ns |  0.61 |    0.01 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 518.3 ns |  48.76 ns |  2.67 ns |  0.61 |    0.01 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 927.5 ns |  31.51 ns |  1.73 ns |  1.08 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 912.5 ns |  35.26 ns |  1.93 ns |  1.07 |    0.01 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 294.2 ns | 126.35 ns |  6.93 ns |  0.34 |    0.01 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 515.0 ns | 280.66 ns | 15.38 ns |  0.60 |    0.02 | 0.0763 |    1280 B |        1.42 |
