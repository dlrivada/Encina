```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 722.2 ns |  12.77 ns |  6.68 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 418.2 ns |   7.16 ns |  4.74 ns |  0.58 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 408.3 ns |   3.52 ns |  2.09 ns |  0.57 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 710.7 ns |  11.68 ns |  6.95 ns |  0.98 |    0.01 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 710.1 ns |  12.53 ns |  7.45 ns |  0.98 |    0.01 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 181.3 ns |   2.65 ns |  1.57 ns |  0.25 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 324.6 ns |   4.63 ns |  3.06 ns |  0.45 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 675.3 ns | 318.08 ns | 17.43 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 424.9 ns |  89.65 ns |  4.91 ns |  0.63 |    0.02 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 408.0 ns |  40.61 ns |  2.23 ns |  0.60 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 723.1 ns | 514.80 ns | 28.22 ns |  1.07 |    0.04 | 0.0639 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 712.1 ns | 308.09 ns | 16.89 ns |  1.05 |    0.03 | 0.0639 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 182.0 ns |  33.96 ns |  1.86 ns |  0.27 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 323.8 ns |  20.29 ns |  1.11 ns |  0.48 |    0.01 | 0.0763 |    1280 B |        1.23 |
