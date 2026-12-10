```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 840.1 ns |   3.13 ns |  2.07 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 517.0 ns |   4.17 ns |  2.48 ns |  0.62 |    0.00 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 520.1 ns |   8.88 ns |  5.87 ns |  0.62 |    0.01 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 914.2 ns |   7.51 ns |  4.97 ns |  1.09 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 913.2 ns |   8.20 ns |  4.88 ns |  1.09 |    0.01 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 283.5 ns |   2.26 ns |  1.49 ns |  0.34 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 500.1 ns |  12.31 ns |  8.15 ns |  0.60 |    0.01 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 850.3 ns | 103.12 ns |  5.65 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 523.6 ns |  13.51 ns |  0.74 ns |  0.62 |    0.00 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 517.4 ns |  17.67 ns |  0.97 ns |  0.61 |    0.00 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 933.8 ns |  53.63 ns |  2.94 ns |  1.10 |    0.01 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 935.8 ns | 365.58 ns | 20.04 ns |  1.10 |    0.02 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 286.6 ns |  75.69 ns |  4.15 ns |  0.34 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 502.1 ns | 173.74 ns |  9.52 ns |  0.59 |    0.01 | 0.0763 |    1280 B |        1.42 |
