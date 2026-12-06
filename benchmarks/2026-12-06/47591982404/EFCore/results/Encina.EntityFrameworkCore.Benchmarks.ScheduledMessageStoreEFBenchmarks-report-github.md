```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.16 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 958.14 μs | 12.375 μs | 18.522 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |  72.81 μs |  1.291 μs |  1.767 μs |  0.08 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 202.95 μs | 12.285 μs | 18.007 μs |  0.21 |    0.02 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 197.44 μs |  7.218 μs | 10.119 μs |  0.21 |    0.01 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 580.73 μs | 11.864 μs | 17.758 μs |  0.61 |    0.02 | 165.23 KB |       0.477 |
