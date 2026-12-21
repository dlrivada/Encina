```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.521 μs |   0.4152 μs | 0.0228 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  60.570 μs |  11.9688 μs | 0.6560 μs |  7.11 |    0.07 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 580.395 μs | 157.7321 μs | 8.6458 μs | 68.11 |    0.89 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  51.244 μs |   5.4526 μs | 0.2989 μs |  6.01 |    0.03 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  64.202 μs |  17.4141 μs | 0.9545 μs |  7.53 |    0.10 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  63.729 μs |  18.3089 μs | 1.0036 μs |  7.48 |    0.10 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  89.709 μs |   9.1479 μs | 0.5014 μs | 10.53 |    0.06 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.758 μs |   0.5813 μs | 0.0319 μs |  0.32 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
