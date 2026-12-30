```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   952.9 ns |   9.92 ns |  6.56 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   581.1 ns |   7.36 ns |  4.38 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   582.0 ns |   6.99 ns |  4.62 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,017.2 ns |  18.38 ns | 12.16 ns |  1.07 |    0.01 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,000.5 ns |  11.43 ns |  6.80 ns |  1.05 |    0.01 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   273.2 ns |   3.44 ns |  2.27 ns |  0.29 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   482.6 ns |  11.44 ns |  6.81 ns |  0.51 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   928.5 ns | 207.51 ns | 11.37 ns |  1.00 |    0.00 | 0.0620 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   573.0 ns |  50.64 ns |  2.78 ns |  0.62 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   569.6 ns |  86.41 ns |  4.74 ns |  0.61 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,015.0 ns | 233.03 ns | 12.77 ns |  1.09 |    0.02 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           |   995.8 ns |  96.81 ns |  5.31 ns |  1.07 |    0.01 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   271.2 ns |  26.38 ns |  1.45 ns |  0.29 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   483.3 ns |  73.63 ns |  4.04 ns |  0.52 |    0.01 | 0.0763 |    1280 B |        1.23 |
