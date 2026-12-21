```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.832 μs |  1.5245 μs | 0.0836 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  76.896 μs |  5.1103 μs | 0.2801 μs |  7.10 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 720.215 μs | 62.1316 μs | 3.4056 μs | 66.49 |    0.52 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  62.563 μs |  7.3512 μs | 0.4029 μs |  5.78 |    0.05 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  78.103 μs |  0.4813 μs | 0.0264 μs |  7.21 |    0.05 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  74.338 μs | 16.7616 μs | 0.9188 μs |  6.86 |    0.09 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 109.763 μs |  8.0192 μs | 0.4396 μs | 10.13 |    0.08 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.255 μs |  0.1554 μs | 0.0085 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
