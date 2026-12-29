```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.272 μs |  4.1045 μs | 0.2250 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  44.122 μs | 11.8467 μs | 0.6494 μs |  7.04 |    0.23 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 424.375 μs | 57.8044 μs | 3.1685 μs | 67.72 |    2.11 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  37.968 μs |  4.0902 μs | 0.2242 μs |  6.06 |    0.19 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  48.303 μs |  6.0931 μs | 0.3340 μs |  7.71 |    0.24 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  45.609 μs | 19.3715 μs | 1.0618 μs |  7.28 |    0.27 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  62.753 μs |  7.5945 μs | 0.4163 μs | 10.01 |    0.31 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.932 μs |  0.4902 μs | 0.0269 μs |  0.31 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
