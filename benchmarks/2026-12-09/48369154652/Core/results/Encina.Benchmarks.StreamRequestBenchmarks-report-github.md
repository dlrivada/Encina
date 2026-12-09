```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.911 μs |  0.4146 μs | 0.0227 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  79.739 μs | 20.3083 μs | 1.1132 μs |  7.31 |    0.09 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 738.268 μs | 88.8055 μs | 4.8677 μs | 67.66 |    0.41 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  60.158 μs |  8.0796 μs | 0.4429 μs |  5.51 |    0.04 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  80.365 μs |  5.8185 μs | 0.3189 μs |  7.37 |    0.03 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  80.809 μs | 14.3180 μs | 0.7848 μs |  7.41 |    0.06 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 112.550 μs |  8.6568 μs | 0.4745 μs | 10.32 |    0.04 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.631 μs |  3.0197 μs | 0.1655 μs |  0.33 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
