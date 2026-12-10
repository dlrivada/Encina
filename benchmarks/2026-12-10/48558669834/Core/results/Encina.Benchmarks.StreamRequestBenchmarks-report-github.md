```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.997 μs |  0.0945 μs | 0.0052 μs |  1.00 |    0.00 |  0.4883 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  76.473 μs |  6.9691 μs | 0.3820 μs |  6.95 |    0.03 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 727.668 μs | 52.4266 μs | 2.8737 μs | 66.17 |    0.23 | 32.2266 |      - |  812416 B |       65.06 |
| Stream_WithPipelineBehaviors            |  61.473 μs |  4.9375 μs | 0.2706 μs |  5.59 |    0.02 |  1.9531 |      - |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  87.866 μs |  4.4625 μs | 0.2446 μs |  7.99 |    0.02 |  3.9063 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  76.189 μs |  9.1494 μs | 0.5015 μs |  6.93 |    0.04 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 114.872 μs |  2.3915 μs | 0.1311 μs | 10.45 |    0.01 |  3.9063 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.971 μs |  0.3402 μs | 0.0186 μs |  0.27 |    0.00 |  0.0114 |      - |     352 B |        0.03 |
