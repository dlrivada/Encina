```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.48GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.162 μs |  0.0932 μs | 0.0051 μs |  1.00 |    0.00 |  0.4883 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  77.158 μs |  7.6972 μs | 0.4219 μs |  6.91 |    0.03 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 748.722 μs | 62.0729 μs | 3.4024 μs | 67.08 |    0.27 | 32.2266 |      - |  812416 B |       65.06 |
| Stream_WithPipelineBehaviors            |  63.942 μs |  4.0539 μs | 0.2222 μs |  5.73 |    0.02 |  1.9531 |      - |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  89.618 μs | 11.5972 μs | 0.6357 μs |  8.03 |    0.05 |  3.9063 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  80.169 μs |  8.9411 μs | 0.4901 μs |  7.18 |    0.04 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 112.712 μs | 10.1166 μs | 0.5545 μs | 10.10 |    0.04 |  3.9063 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.973 μs |  0.2670 μs | 0.0146 μs |  0.27 |    0.00 |  0.0114 |      - |     352 B |        0.03 |
