```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.648 μs |  0.8108 μs | 0.0444 μs |  1.00 |    0.00 | 0.1450 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  54.274 μs |  3.4706 μs | 0.1902 μs |  7.10 |    0.04 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 519.138 μs | 51.9093 μs | 2.8453 μs | 67.88 |    0.47 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  39.203 μs |  0.5562 μs | 0.0305 μs |  5.13 |    0.03 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  58.239 μs |  2.6676 μs | 0.1462 μs |  7.61 |    0.04 | 1.1597 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  53.685 μs |  0.5128 μs | 0.0281 μs |  7.02 |    0.04 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  79.498 μs |  2.8845 μs | 0.1581 μs | 10.39 |    0.06 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.502 μs |  0.0808 μs | 0.0044 μs |  0.33 |    0.00 | 0.0038 |     352 B |        0.03 |
