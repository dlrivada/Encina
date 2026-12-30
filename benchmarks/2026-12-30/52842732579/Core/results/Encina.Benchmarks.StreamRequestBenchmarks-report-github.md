```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.013 μs |   3.7650 μs | 0.2064 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  39.770 μs |   6.8829 μs | 0.3773 μs |  6.62 |    0.20 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 420.403 μs | 122.8197 μs | 6.7322 μs | 69.98 |    2.26 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  34.281 μs |  17.5959 μs | 0.9645 μs |  5.71 |    0.22 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  44.041 μs |  48.9321 μs | 2.6821 μs |  7.33 |    0.44 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  40.050 μs |   6.6099 μs | 0.3623 μs |  6.67 |    0.20 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  57.786 μs |  20.8282 μs | 1.1417 μs |  9.62 |    0.33 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.847 μs |   0.1041 μs | 0.0057 μs |  0.31 |    0.01 |  0.0210 |      - |     352 B |        0.03 |
