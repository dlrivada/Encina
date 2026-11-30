```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.466 μs |  0.2527 μs | 0.0139 μs |  1.00 |    0.00 |  0.7629 |      - |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  41.841 μs |  3.6712 μs | 0.2012 μs |  6.47 |    0.03 |  5.1880 |      - |   87025 B |        6.77 |
| Stream_LargeDataset_1000Items           | 392.205 μs | 52.2511 μs | 2.8641 μs | 60.66 |    0.40 | 49.3164 | 0.4883 |  828636 B |       64.42 |
| Stream_WithPipelineBehaviors            |  35.887 μs |  3.5092 μs | 0.1924 μs |  5.55 |    0.03 |  3.0518 |      - |   51553 B |        4.01 |
| Stream_MaterializeToList_100Items       |  42.857 μs |  7.2547 μs | 0.3977 μs |  6.63 |    0.05 |  5.7373 | 0.0610 |   96841 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  42.216 μs |  6.6182 μs | 0.3628 μs |  6.53 |    0.05 |  5.1880 |      - |   87025 B |        6.77 |
| Stream_WithCancellation_EarlyExit       |  65.786 μs | 64.2505 μs | 3.5218 μs | 10.17 |    0.47 |  6.1035 | 0.1221 |  102489 B |        7.97 |
| Stream_DirectHandlerInvocation_NoEncina |   2.221 μs |  0.3304 μs | 0.0181 μs |  0.34 |    0.00 |  0.0229 |      - |     400 B |        0.03 |
