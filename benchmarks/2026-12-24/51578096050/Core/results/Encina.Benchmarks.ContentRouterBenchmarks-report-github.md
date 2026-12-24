```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,047.3 ns |  17.64 ns | 11.67 ns |  1.00 |    0.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   673.1 ns |   4.90 ns |  2.92 ns |  0.64 |    0.01 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   689.1 ns |   2.26 ns |  1.35 ns |  0.66 |    0.01 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,109.1 ns |   6.73 ns |  4.45 ns |  1.06 |    0.01 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,107.7 ns |   5.38 ns |  3.56 ns |  1.06 |    0.01 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   353.1 ns |   3.04 ns |  2.01 ns |  0.34 |    0.00 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   628.3 ns |  13.29 ns |  8.79 ns |  0.60 |    0.01 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,041.7 ns | 379.29 ns | 20.79 ns |  1.00 |    0.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   679.3 ns |  51.21 ns |  2.81 ns |  0.65 |    0.01 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   670.1 ns |  55.98 ns |  3.07 ns |  0.64 |    0.01 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,098.4 ns |  71.53 ns |  3.92 ns |  1.05 |    0.02 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,065.4 ns |  78.01 ns |  4.28 ns |  1.02 |    0.02 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   353.6 ns |  40.13 ns |  2.20 ns |  0.34 |    0.01 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   623.5 ns | 210.16 ns | 11.52 ns |  0.60 |    0.01 | 0.0153 |    1280 B |        1.23 |
