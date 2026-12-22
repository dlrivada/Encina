```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   5.856 μs |  1.5928 μs | 0.0873 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  39.950 μs |  9.0262 μs | 0.4948 μs |  6.82 |    0.12 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 383.544 μs | 22.3158 μs | 1.2232 μs | 65.51 |    0.87 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  35.157 μs |  6.0877 μs | 0.3337 μs |  6.00 |    0.09 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  42.840 μs | 21.1412 μs | 1.1588 μs |  7.32 |    0.20 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  38.946 μs |  0.4698 μs | 0.0258 μs |  6.65 |    0.09 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  58.183 μs |  8.1309 μs | 0.4457 μs |  9.94 |    0.15 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.891 μs |  0.1324 μs | 0.0073 μs |  0.32 |    0.00 |  0.0210 |      - |     352 B |        0.03 |
