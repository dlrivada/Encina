```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.966 μs |  1.6819 μs | 0.0922 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  74.721 μs |  1.0775 μs | 0.0591 μs |  6.81 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 720.483 μs | 75.7069 μs | 4.1498 μs | 65.71 |    0.58 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  61.764 μs |  1.5185 μs | 0.0832 μs |  5.63 |    0.04 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  79.429 μs |  7.9324 μs | 0.4348 μs |  7.24 |    0.06 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  74.992 μs |  5.2730 μs | 0.2890 μs |  6.84 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 114.533 μs |  5.4314 μs | 0.2977 μs | 10.45 |    0.08 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.342 μs |  0.8183 μs | 0.0449 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
