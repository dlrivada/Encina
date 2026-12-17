```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.942 μs |  1.1521 μs | 0.0632 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  62.580 μs | 10.6007 μs | 0.5811 μs |  7.00 |    0.07 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 607.287 μs | 91.0952 μs | 4.9932 μs | 67.91 |    0.64 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  50.703 μs |  4.6475 μs | 0.2547 μs |  5.67 |    0.04 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  70.072 μs |  5.6902 μs | 0.3119 μs |  7.84 |    0.06 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  64.474 μs | 11.5614 μs | 0.6337 μs |  7.21 |    0.08 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  93.879 μs |  4.6080 μs | 0.2526 μs | 10.50 |    0.07 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.820 μs |  0.7789 μs | 0.0427 μs |  0.32 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
