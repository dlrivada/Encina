```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.930 μs |  0.2220 μs | 0.0122 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  62.758 μs | 14.1962 μs | 0.7781 μs |  7.03 |    0.08 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 596.356 μs | 62.8242 μs | 3.4436 μs | 66.78 |    0.34 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  50.460 μs | 23.4588 μs | 1.2859 μs |  5.65 |    0.12 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  67.132 μs |  7.7140 μs | 0.4228 μs |  7.52 |    0.04 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  64.349 μs | 35.7727 μs | 1.9608 μs |  7.21 |    0.19 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  91.120 μs |  4.9092 μs | 0.2691 μs | 10.20 |    0.03 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.814 μs |  1.0683 μs | 0.0586 μs |  0.32 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
