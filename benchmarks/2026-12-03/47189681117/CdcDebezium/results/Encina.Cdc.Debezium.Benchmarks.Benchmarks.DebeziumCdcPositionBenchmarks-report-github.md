```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.004 ns |  1.214 ns | 0.0665 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 39.554 ns | 29.854 ns | 1.6364 ns |  6.59 |    0.24 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 35.853 ns | 16.342 ns | 0.8958 ns |  5.97 |    0.14 | 0.0018 |     152 B |        6.33 |
