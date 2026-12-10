```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.617 μs |  0.5507 μs | 0.0302 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  61.494 μs |  6.6882 μs | 0.3666 μs |  7.14 |    0.04 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 571.702 μs | 19.3552 μs | 1.0609 μs | 66.34 |    0.23 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  48.131 μs |  1.9457 μs | 0.1067 μs |  5.59 |    0.02 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  68.529 μs |  3.3417 μs | 0.1832 μs |  7.95 |    0.03 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  62.222 μs | 28.3401 μs | 1.5534 μs |  7.22 |    0.16 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  88.244 μs | 18.0226 μs | 0.9879 μs | 10.24 |    0.10 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.929 μs |  0.2020 μs | 0.0111 μs |  0.34 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
