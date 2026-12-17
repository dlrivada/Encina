```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.741 ns |  2.574 ns | 0.1411 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 48.035 ns | 20.620 ns | 1.1303 ns |  7.13 |    0.20 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 38.262 ns | 16.188 ns | 0.8873 ns |  5.68 |    0.15 | 0.0018 |     152 B |        6.33 |
