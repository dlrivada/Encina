```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 838.7 ns |  14.01 ns |  9.26 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 514.5 ns |   3.52 ns |  2.33 ns |  0.61 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 502.7 ns |   5.91 ns |  3.91 ns |  0.60 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 883.5 ns |   6.44 ns |  3.37 ns |  1.05 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 895.7 ns |  10.01 ns |  6.62 ns |  1.07 | 0.0563 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 267.5 ns |   3.07 ns |  2.03 ns |  0.32 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 474.8 ns |   8.57 ns |  5.67 ns |  0.57 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 833.6 ns |  29.40 ns |  1.61 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 530.4 ns | 232.97 ns | 12.77 ns |  0.64 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 516.6 ns |  30.68 ns |  1.68 ns |  0.62 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 918.8 ns | 136.95 ns |  7.51 ns |  1.10 | 0.0563 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 909.0 ns | 147.15 ns |  8.07 ns |  1.09 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 277.6 ns |  68.61 ns |  3.76 ns |  0.33 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 491.7 ns | 140.41 ns |  7.70 ns |  0.59 | 0.0763 |    1280 B |        1.42 |
