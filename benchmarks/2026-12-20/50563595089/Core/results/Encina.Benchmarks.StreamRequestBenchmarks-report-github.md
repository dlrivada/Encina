```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.002 μs | 0.1346 μs | 0.2014 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  40.473 μs | 0.7856 μs | 1.1758 μs |  6.75 |    0.29 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 381.053 μs | 4.9124 μs | 7.2006 μs | 63.55 |    2.38 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  34.009 μs | 0.6714 μs | 0.9412 μs |  5.67 |    0.24 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  43.150 μs | 0.7043 μs | 1.0324 μs |  7.20 |    0.29 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  40.864 μs | 0.7903 μs | 1.1584 μs |  6.82 |    0.29 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  59.082 μs | 1.1857 μs | 1.7380 μs |  9.85 |    0.43 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.891 μs | 0.0183 μs | 0.0268 μs |  0.32 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
