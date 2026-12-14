```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.571 μs |  3.118 μs | 0.1709 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  59.242 μs |  4.699 μs | 0.2576 μs |  6.91 |    0.12 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 559.807 μs | 79.554 μs | 4.3606 μs | 65.33 |    1.22 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  46.837 μs |  2.810 μs | 0.1540 μs |  5.47 |    0.10 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  66.212 μs |  8.813 μs | 0.4831 μs |  7.73 |    0.14 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  62.722 μs |  4.130 μs | 0.2264 μs |  7.32 |    0.13 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  87.075 μs |  5.931 μs | 0.3251 μs | 10.16 |    0.18 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.713 μs |  1.370 μs | 0.0751 μs |  0.32 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
