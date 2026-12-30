```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   930.2 ns |  18.34 ns | 12.13 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   583.4 ns |   9.50 ns |  6.28 ns |  0.63 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   571.9 ns |   6.89 ns |  4.10 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,003.9 ns |  15.31 ns | 10.13 ns |  1.08 |    0.02 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     |   990.1 ns |  18.29 ns | 12.10 ns |  1.06 |    0.02 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   277.7 ns |   6.20 ns |  4.10 ns |  0.30 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   478.6 ns |   8.52 ns |  5.07 ns |  0.51 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   945.0 ns | 444.34 ns | 24.36 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   579.8 ns | 182.99 ns | 10.03 ns |  0.61 |    0.02 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   574.7 ns |  60.43 ns |  3.31 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,003.6 ns |  62.76 ns |  3.44 ns |  1.06 |    0.02 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           |   997.7 ns | 134.48 ns |  7.37 ns |  1.06 |    0.02 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   314.8 ns |  88.22 ns |  4.84 ns |  0.33 |    0.01 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   470.5 ns | 131.13 ns |  7.19 ns |  0.50 |    0.01 | 0.0763 |    1280 B |        1.23 |
