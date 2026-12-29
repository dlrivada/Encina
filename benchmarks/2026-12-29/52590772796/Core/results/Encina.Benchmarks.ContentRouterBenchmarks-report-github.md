```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 698.6 ns |    32.32 ns | 21.38 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 445.7 ns |     8.51 ns |  5.63 ns |  0.64 |    0.02 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 419.9 ns |    12.13 ns |  8.02 ns |  0.60 |    0.02 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 747.6 ns |    32.27 ns | 19.20 ns |  1.07 |    0.04 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 752.5 ns |     8.37 ns |  5.54 ns |  1.08 |    0.03 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 186.3 ns |     6.20 ns |  4.10 ns |  0.27 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 335.5 ns |     9.39 ns |  6.21 ns |  0.48 |    0.02 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |          |             |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 673.7 ns |    24.67 ns |  1.35 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 429.8 ns |    98.20 ns |  5.38 ns |  0.64 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 433.0 ns |   116.27 ns |  6.37 ns |  0.64 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 721.9 ns |   364.95 ns | 20.00 ns |  1.07 |    0.03 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 751.4 ns | 1,026.82 ns | 56.28 ns |  1.12 |    0.07 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 185.8 ns |   122.64 ns |  6.72 ns |  0.28 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 337.1 ns |    60.48 ns |  3.32 ns |  0.50 |    0.00 | 0.0763 |    1280 B |        1.23 |
