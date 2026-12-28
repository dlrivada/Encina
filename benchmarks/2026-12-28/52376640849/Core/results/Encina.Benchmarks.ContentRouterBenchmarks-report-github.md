```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 721.8 ns |  15.72 ns |  9.35 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 452.6 ns |  13.28 ns |  7.90 ns |  0.63 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 437.2 ns |   3.69 ns |  2.20 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 753.5 ns |  38.87 ns | 25.71 ns |  1.04 |    0.04 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 746.9 ns |  20.32 ns | 13.44 ns |  1.03 |    0.02 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 186.9 ns |   5.61 ns |  3.71 ns |  0.26 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 333.7 ns |  18.79 ns | 12.43 ns |  0.46 |    0.02 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 705.4 ns | 131.91 ns |  7.23 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 444.5 ns | 117.03 ns |  6.41 ns |  0.63 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 443.5 ns |  31.18 ns |  1.71 ns |  0.63 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 736.8 ns | 365.27 ns | 20.02 ns |  1.04 |    0.03 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 770.6 ns | 405.20 ns | 22.21 ns |  1.09 |    0.03 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 198.4 ns |  74.92 ns |  4.11 ns |  0.28 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 347.6 ns | 223.23 ns | 12.24 ns |  0.49 |    0.02 | 0.0763 |    1280 B |        1.23 |
