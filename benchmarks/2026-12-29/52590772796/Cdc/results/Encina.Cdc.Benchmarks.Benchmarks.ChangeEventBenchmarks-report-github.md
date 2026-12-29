```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 19.799 ns | 17.0808 ns | 0.9363 ns |  0.55 |    0.02 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.950 ns |  0.0490 ns | 0.0027 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.901 ns |  4.4932 ns | 0.2463 ns |  0.31 |    0.01 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 35.705 ns | 13.8480 ns | 0.7591 ns |  1.00 |    0.00 | 0.0007 |      56 B |        1.00 |
