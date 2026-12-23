```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.504 μs |   1.3387 μs | 0.0734 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  61.413 μs |   6.5012 μs | 0.3564 μs |  7.22 |    0.07 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 565.108 μs | 144.4364 μs | 7.9170 μs | 66.45 |    0.95 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  47.743 μs |   1.3132 μs | 0.0720 μs |  5.61 |    0.04 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  64.900 μs |   7.2416 μs | 0.3969 μs |  7.63 |    0.07 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  60.074 μs |   7.7898 μs | 0.4270 μs |  7.06 |    0.07 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  88.691 μs |   9.8029 μs | 0.5373 μs | 10.43 |    0.10 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.786 μs |   0.1441 μs | 0.0079 μs |  0.33 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
