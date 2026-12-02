```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.093 μs |  0.3486 μs | 0.0191 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  79.237 μs |  9.1576 μs | 0.5020 μs |  7.14 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 755.148 μs | 47.9478 μs | 2.6282 μs | 68.07 |    0.23 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  65.243 μs | 16.6363 μs | 0.9119 μs |  5.88 |    0.07 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  82.081 μs | 12.2532 μs | 0.6716 μs |  7.40 |    0.05 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  82.003 μs |  8.7089 μs | 0.4774 μs |  7.39 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 113.199 μs | 14.2243 μs | 0.7797 μs | 10.20 |    0.06 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.630 μs |  1.0272 μs | 0.0563 μs |  0.33 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
