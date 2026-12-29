```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 728.2 ns |   3.88 ns |  2.03 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 440.4 ns |  18.90 ns | 11.25 ns |  0.60 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 454.5 ns |  14.23 ns |  8.47 ns |  0.62 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 780.4 ns |  14.32 ns |  8.52 ns |  1.07 |    0.01 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 750.3 ns |  12.17 ns |  7.24 ns |  1.03 |    0.01 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 198.7 ns |   6.86 ns |  4.54 ns |  0.27 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 352.6 ns |   6.09 ns |  4.03 ns |  0.48 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 700.0 ns | 108.16 ns |  5.93 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 439.2 ns |  72.94 ns |  4.00 ns |  0.63 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 453.5 ns | 203.56 ns | 11.16 ns |  0.65 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 749.2 ns | 189.14 ns | 10.37 ns |  1.07 |    0.02 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 750.4 ns | 122.62 ns |  6.72 ns |  1.07 |    0.01 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 196.5 ns |  67.90 ns |  3.72 ns |  0.28 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 363.5 ns | 242.72 ns | 13.30 ns |  0.52 |    0.02 | 0.0763 |    1280 B |        1.23 |
