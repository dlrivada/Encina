```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 596.6 ns |   7.17 ns | 4.27 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 376.7 ns |   4.11 ns | 2.72 ns |  0.63 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 376.7 ns |   3.44 ns | 2.05 ns |  0.63 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 648.5 ns |  13.17 ns | 7.84 ns |  1.09 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 642.3 ns |   8.60 ns | 4.50 ns |  1.08 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 176.8 ns |   3.05 ns | 2.02 ns |  0.30 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 312.5 ns |   3.27 ns | 2.16 ns |  0.52 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 601.9 ns |  74.97 ns | 4.11 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 369.9 ns | 101.08 ns | 5.54 ns |  0.61 | 0.0319 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 369.8 ns |  22.31 ns | 1.22 ns |  0.61 | 0.0319 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 646.2 ns | 110.34 ns | 6.05 ns |  1.07 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 640.8 ns |  61.86 ns | 3.39 ns |  1.06 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 175.9 ns |  33.58 ns | 1.84 ns |  0.29 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 316.6 ns | 143.26 ns | 7.85 ns |  0.53 | 0.0763 |    1280 B |        1.42 |
