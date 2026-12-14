```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 825.1 ns |   6.93 ns |  4.58 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 506.2 ns |   3.26 ns |  1.94 ns |  0.61 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 497.6 ns |   2.52 ns |  1.50 ns |  0.60 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 894.1 ns |   6.04 ns |  4.00 ns |  1.08 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 900.8 ns |  17.13 ns | 11.33 ns |  1.09 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 268.9 ns |   1.61 ns |  0.96 ns |  0.33 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 472.9 ns |   5.85 ns |  3.87 ns |  0.57 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 830.1 ns |  51.95 ns |  2.85 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 511.1 ns |  33.52 ns |  1.84 ns |  0.62 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 503.6 ns |  53.02 ns |  2.91 ns |  0.61 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 893.8 ns | 139.29 ns |  7.63 ns |  1.08 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 925.3 ns |  98.60 ns |  5.40 ns |  1.11 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 274.3 ns |  18.67 ns |  1.02 ns |  0.33 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 467.3 ns | 129.96 ns |  7.12 ns |  0.56 | 0.0763 |    1280 B |        1.42 |
