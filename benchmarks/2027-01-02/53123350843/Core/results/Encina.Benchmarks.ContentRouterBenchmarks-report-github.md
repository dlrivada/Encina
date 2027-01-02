```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 729.2 ns |  30.74 ns | 20.33 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 435.2 ns |  10.57 ns |  6.99 ns |  0.60 |    0.02 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 438.2 ns |  10.84 ns |  5.67 ns |  0.60 |    0.02 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 732.3 ns |  12.17 ns |  6.37 ns |  1.00 |    0.03 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 754.0 ns |  13.43 ns |  8.89 ns |  1.03 |    0.03 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 199.4 ns |   9.95 ns |  6.58 ns |  0.27 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 364.9 ns |   5.59 ns |  3.33 ns |  0.50 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 716.1 ns |  55.56 ns |  3.05 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 444.3 ns |  35.13 ns |  1.93 ns |  0.62 |    0.00 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 453.0 ns |  13.65 ns |  0.75 ns |  0.63 |    0.00 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 760.8 ns |  94.12 ns |  5.16 ns |  1.06 |    0.01 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 781.7 ns | 351.65 ns | 19.28 ns |  1.09 |    0.02 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 206.7 ns |  47.78 ns |  2.62 ns |  0.29 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 352.0 ns | 136.42 ns |  7.48 ns |  0.49 |    0.01 | 0.0763 |    1280 B |        1.23 |
