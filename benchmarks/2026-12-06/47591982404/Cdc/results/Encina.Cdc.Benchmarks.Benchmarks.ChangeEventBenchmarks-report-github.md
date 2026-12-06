```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.085 ns | 0.5290 ns | 0.7754 ns | 19.840 ns |  0.54 |    0.02 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.927 ns | 0.0069 ns | 0.0104 ns |  2.927 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.790 ns | 0.3201 ns | 0.4692 ns | 12.541 ns |  0.34 |    0.01 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.245 ns | 0.1116 ns | 0.1635 ns | 37.288 ns |  1.00 |    0.00 | 0.0007 |      56 B |        1.00 |
