```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,227.5 ns |  10.26 ns |  6.79 ns |  1.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   728.3 ns |   9.01 ns |  5.36 ns |  0.59 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   707.5 ns |   6.73 ns |  4.00 ns |  0.58 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,331.8 ns |  11.26 ns |  7.45 ns |  1.08 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,297.5 ns |  12.64 ns |  8.36 ns |  1.06 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   343.8 ns |   4.67 ns |  3.09 ns |  0.28 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   590.6 ns |  10.75 ns |  7.11 ns |  0.48 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,202.3 ns | 112.91 ns |  6.19 ns |  1.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   729.3 ns | 142.26 ns |  7.80 ns |  0.61 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   719.8 ns |  90.21 ns |  4.94 ns |  0.60 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,325.3 ns | 194.33 ns | 10.65 ns |  1.10 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,289.3 ns |  33.68 ns |  1.85 ns |  1.07 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   350.0 ns |  23.68 ns |  1.30 ns |  0.29 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   587.3 ns |  59.45 ns |  3.26 ns |  0.49 | 0.0763 |    1280 B |        1.23 |
