```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.820 μs |  0.2614 μs | 0.0143 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  64.018 μs |  5.9760 μs | 0.3276 μs |  7.26 |    0.03 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 632.631 μs | 84.2768 μs | 4.6195 μs | 71.73 |    0.46 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  49.218 μs |  9.1618 μs | 0.5022 μs |  5.58 |    0.05 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  69.681 μs |  9.5696 μs | 0.5245 μs |  7.90 |    0.05 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  62.925 μs |  8.2307 μs | 0.4512 μs |  7.13 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  90.228 μs |  7.0073 μs | 0.3841 μs | 10.23 |    0.04 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.870 μs |  1.0780 μs | 0.0591 μs |  0.33 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
